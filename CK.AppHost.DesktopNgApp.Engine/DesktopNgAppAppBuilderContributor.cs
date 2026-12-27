using CK.AppHost.DesktopNgApp;
using CK.Core;
using CK.TS.Angular;
using System;
using System.Linq;

[assembly: CK.Setup.AppBuilderContributor( typeof( CK.Setup.DesktopNgAppAppBuilderContributor ) )]

namespace CK.Setup;

/// <summary>
/// The build of a desktop application, the App whose client enables the <see cref="DesktopNgAppOption"/> (the "DesktopNgApp"
/// option of its "NgApp" feature). The window shows one client: two clients of an App with the option are an error.
/// </summary>
public sealed class DesktopNgAppAppBuilderContributor : IAppBuilderContributor
{
    readonly PartyClientAppBuilderContributor _clients;

    /// <summary>
    /// Initializes a new contributor.
    /// </summary>
    /// <param name="clients">The declared clients of the parties.</param>
    public DesktopNgAppAppBuilderContributor( PartyClientAppBuilderContributor clients ) => _clients = clients;

    /// <inheritdoc />
    public bool Contribute( IActivityMonitor monitor, AppBuilderContext context )
    {
        // The feature that owns the option: "NgApp".
        var featureName = typeof( NgAppClientFeature ).GetCustomAttributes( inherit: false ).OfType<IConfigurableTypeAttribute>().Single().Name;
        bool success = true;
        foreach( var app in _clients.Clients.Where( c => c.IsOptionEnabled( featureName, typeof( DesktopNgAppOption ) ) ).GroupBy( c => c.App ) )
        {
            var clients = app.ToList();
            if( clients.Count > 1 )
            {
                monitor.Error( $"The clients '{clients.Select( c => c.Name ).Concatenate( "', '" )}' of {app.Key} enable the \"DesktopNgApp\" option: the desktop window shows one client." );
                success = false;
                continue;
            }
            monitor.Info( $"The desktop window of {app.Key} shows its client '{clients[0].Name}'." );
        }
        return success;
    }
}
