using CK.AppHost.DesktopNgApp;
using CK.Core;
using CK.TS.Angular;
using System;
using System.Linq;

[assembly: CK.Setup.AppBuilderContributor( typeof( CK.Setup.DesktopNgAppAppBuilderContributor ) )]

namespace CK.Setup;

/// <summary>
/// The build of a desktop application: the App whose client enables the <see cref="DesktopNgAppOption"/> (the "DesktopNgApp"
/// option of its "NgApp" feature) must have an in-process endpoint: the deployment that makes it a desktop application
/// writes <c>"HttpEndpoint": { "InProcess": true }</c> in the "Local" of its party (or a "Defaults" above it), its
/// absence is an error. The window shows one client: two clients of an App with the option are an error.
/// </summary>
public sealed class DesktopNgAppAppBuilderContributor : IAppBuilderContributor
{
    /// <summary>
    /// The path of the key, in the configuration of the App, that makes the endpoint of the party in process.
    /// </summary>
    public const string InProcessPath = "AppIdentity:Local:HttpEndpoint:InProcess";

    readonly AppIdentityAppBuilderContributor _appIdentity;

    /// <summary>
    /// Initializes a new contributor.
    /// </summary>
    /// <param name="appIdentity">The parties and their declared clients.</param>
    public DesktopNgAppAppBuilderContributor( AppIdentityAppBuilderContributor appIdentity ) => _appIdentity = appIdentity;

    /// <inheritdoc />
    public bool Contribute( IActivityMonitor monitor, AppBuilderContext context )
    {
        // The feature that owns the option: "NgApp".
        var featureName = typeof( NgAppClientFeature ).GetCustomAttributes( inherit: false ).OfType<IConfigurableTypeAttribute>().Single().Name;
        bool success = true;
        foreach( var app in _appIdentity.Clients.Where( c => c.IsOptionEnabled( featureName, typeof( DesktopNgAppOption ) ) ).GroupBy( c => c.App ) )
        {
            var clients = app.ToList();
            if( clients.Count > 1 )
            {
                monitor.Error( $"The clients '{clients.Select( c => c.Name ).Concatenate( "', '" )}' of {app.Key} enable the \"DesktopNgApp\" option: the desktop window shows one client." );
                success = false;
                continue;
            }
            if( !IsInProcess( app.Key ) )
            {
                monitor.Error( $"The client '{clients[0].Name}' of {app.Key} enables the \"DesktopNgApp\" option: the endpoint of its party must be in process (\"{InProcessPath}\": true, written by the deployment that makes it a desktop application)." );
                success = false;
                continue;
            }
            monitor.Info( $"The endpoint of {app.Key} is in process (the desktop window shows its client '{clients[0].Name}'): no port is opened." );
        }
        return success;
    }

    // The nearest declaration of the "InProcess" option of the "HttpEndpoint" feature of the root party: its "Local", then
    // the "Defaults" above it. The option is enabled by true or its section.
    static bool IsInProcess( AppConfiguration app )
    {
        var local = app.Configuration.GetSection( "AppIdentity:Local" );
        var endpoint = ConfigurationModelReader.GetSectionAndDefaults( local, "HttpEndpoint", allowDefaults: true ).FirstOrDefault( l => l != null );
        if( endpoint == null || IsFalse( endpoint ) ) return false;
        var option = ConfigurationModelReader.GetSectionAndDefaults( local, "HttpEndpoint:InProcess", allowDefaults: true ).FirstOrDefault( l => l != null );
        return option != null && (option.GetChildren().Any() || string.Equals( option.Value, "true", StringComparison.OrdinalIgnoreCase ));

        static bool IsFalse( ImmutableConfigurationSection s ) => string.Equals( s.Value, "false", StringComparison.OrdinalIgnoreCase );
    }
}
