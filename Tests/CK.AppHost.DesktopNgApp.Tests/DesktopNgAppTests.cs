using CK.AppHost.Desktop;
using CK.AppIdentity;
using CK.Core;
using CK.Setup;
using CK.Testing;
using CK.TS.Angular;
using CK.TypeScript;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NUnit.Framework;
using Shouldly;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using static CK.Testing.MonitorTestHelper;

namespace CK.AppHost.DesktopNgApp.Tests;

[TestFixture]
public class DesktopNgAppTests
{
    #region The option

    static UserMessageCollector Collector() => new UserMessageCollector( new CurrentCultureInfo( new TranslationService(), NormalizedCultureInfo.CodeDefault ) );

    static DesktopNgAppConfiguration? Read( string json, UserMessageCollector collector )
    {
        ConfigurationModelReader.TryRead<DesktopNgAppConfiguration>( ImmutableConfigurationSection.CreateFromJson( "NgApp", "DesktopNgApp", json ),
                                                                     "NgApp:DesktopNgApp",
                                                                     collector,
                                                                     out var configuration );
        return configuration;
    }

    [TestCase( """{ "Width": 0 }""" )]
    [TestCase( """{ "Color": "Blue" }""" )]
    [TestCase( """{ "Client": "App" }""" )]
    public void an_invalid_configuration_is_an_error( string json )
    {
        var collector = Collector();
        Read( json, collector ).ShouldBeNull();
        collector.UserMessages.ShouldContain( m => m.Level == UserMessageLevel.Error );
    }

    // The App builder: the AppIdentity and PartyClient contributors, then the DesktopNgApp one. The party is the "AppIdentity" section of
    // the App.
    static (AppBuilderContext Context, bool Success) Contribute( string party )
    {
        var engine = new EngineConfiguration();
        var section = ImmutableConfigurationSection.CreateFromJson( "ckonf:Apps", "Sample", $$"""{ "AppIdentity": {{party}} }""" );
        var a = new AppConfiguration( "Sample", TestHelper.TestProjectFolder, TestHelper.TestProjectFolder, section, engine.FirstBinPath );
        a.ConfigurableTypes = [typeof( NgAppClientFeature ), typeof( HostingClientFeature ), typeof( DesktopNgAppOption )];
        var context = new AppBuilderContext( engine, [a] );
        var appIdentity = new AppIdentityAppBuilderContributor();
        var clients = new PartyClientAppBuilderContributor( appIdentity );
        var success = appIdentity.Contribute( TestHelper.Monitor, context );
        success &= clients.Contribute( TestHelper.Monitor, context );
        success &= new DesktopNgAppAppBuilderContributor( clients ).Contribute( TestHelper.Monitor, context );
        return (context, success);
    }

    [Test]
    public void the_window_shows_one_client()
    {
        using( TestHelper.Monitor.CollectTexts( out var texts ) )
        {
            var (_, success) = Contribute( """
                { "FullName": "Sample/$Sample",
                  "Local": { "PartyClient": {
                    "App": { "NgApp": { "DesktopNgApp": true }, "Hosting": true },
                    "Other": { "NgApp": { "DesktopNgApp": true }, "Hosting": true } } } }
                """ );
            success.ShouldBeFalse();
            texts.ShouldContain( t => t.Contains( "The clients 'App', 'Other' of App 'Sample' enable the \"DesktopNgApp\" option: the desktop window shows one client." ) );
        }
        Contribute( """
            { "FullName": "Sample/$Sample",
              "Local": { "PartyClient": {
                "App": { "NgApp": { "DesktopNgApp": true }, "Hosting": true },
                "Other": { "NgApp": true, "Hosting": true } } } }
            """ ).Success.ShouldBeTrue();
    }

    [TestCase( "CK/$Configurator/#Production", "CK-Configurator" )]
    [TestCase( "Sample/Auth3/$Front/#Dev", "Sample-Auth3-Front" )]
    public void the_folder_of_the_logs_of_a_published_application( string fullName, string expected )
    {
        DesktopHostRunner.GetLogFolderName( fullName ).ShouldBe( expected );
    }

    #endregion

    #region The window and the url of its client

    static IStObjMap? _map;
    static NormalizedPath _root;

    // The App (served at "/") and the MiniApp (served at "/mini-app"), both built: the host runs in Production.
    static async Task<IStObjMap> GetMapAsync()
    {
        if( _map == null )
        {
            _root = TestHelper.CleanupFolder( TestHelper.GetTypeScriptGeneratedOnlyTargetProjectPath(), false );
            _map = (await CreateEngineConfiguration().RunSuccessfullyAsync()).LoadMap();
            CreateBuiltClient( _root.AppendPart( "App" ), "App" );
            CreateBuiltClient( _root.AppendPart( "MiniApp" ), "MiniApp" );
        }
        return _map;

        static void CreateBuiltClient( NormalizedPath projectPath, string name )
        {
            var output = projectPath.Combine( $"dist/{name}/browser" );
            Directory.CreateDirectory( output );
            File.WriteAllText( output.AppendPart( "index.html" ), name );
        }
    }

    static EngineConfiguration CreateEngineConfiguration()
    {
        var configuration = TestHelper.CreateDefaultEngineConfiguration();
        configuration.FirstBinPath.Path = TestHelper.BinFolder;
        configuration.FirstBinPath.Assemblies.Add( AspNetServerTestHelperExtensions.HttpEndpointAssembly );
        configuration.FirstBinPath.Types.Add( typeof( ClientsHosting ),
                                              typeof( PartyComponentDirectory ),
                                              typeof( PartyComponentOptionDirectory ),
                                              typeof( InProcessHttpEndpointOption ),
                                              typeof( PartyClientFeatureDriver ),
                                              typeof( HostingClientFeature ),
                                              typeof( HostingClientFeatureDriver ),
                                              typeof( TypeScriptClientFeature ),
                                              typeof( TypeScriptClientFeatureDriver ),
                                              typeof( NgAppClientFeature ),
                                              typeof( NgAppClientFeatureDriver ),
                                              typeof( DesktopNgAppOption ),
                                              typeof( DesktopNgAppRunner ),
                                              typeof( AppIdentityConfiguration ) );
        return configuration;
    }

    // Both clients are declared (their TypeScript project, their web build and their hosting: what the build burns in a
    // host); the option is enabled on the given clients, the endpoint is in process.
    static void Declare( MutableConfigurationSection c, params string[] desktop )
    {
        c["Local:HttpEndpoint:InProcess"] = "true";
        foreach( var name in new[] { "App", "MiniApp" } )
        {
            var project = _root.AppendPart( name );
            c[$"Local:PartyClient:{name}:TypeScript:ProjectPath"] = project.StartsWith( TestHelper.TestProjectFolder )
                                                                        ? project.RemovePrefix( TestHelper.TestProjectFolder ).Path
                                                                        : project.Path;
            c[$"Local:PartyClient:{name}:NgApp:RequestPath"] = name == "App" ? "/" : "/mini-app";
            c[$"Local:PartyClient:{name}:NgApp:DevServerPort"] = name == "App" ? "4200" : "4201";
            if( desktop.Contains( name ) ) c[$"Local:PartyClient:{name}:NgApp:DesktopNgApp:Title"] = $"The {name}";
            c[$"Local:PartyClient:{name}:Hosting"] = "true";
        }
    }

    static async Task<IHost> CreateHostAsync( params string[] desktop )
    {
        var map = await GetMapAsync();
        var builder = Host.CreateApplicationBuilder( new HostApplicationBuilderSettings
        {
            DisableDefaults = true,
            EnvironmentName = "Production",
            ContentRootPath = TestHelper.TestProjectFolder
        } );
        var c = new MutableConfigurationSection( "AppIdentity" );
        c["FullName"] = "Test/$Server";
        c["StoreRootPath"] = "TestStore";
        Declare( c, desktop );
        builder.Configuration.AddInMemoryCollection( c.AsEnumerable() );
        builder.Services.AddScoped<IActivityMonitor, ActivityMonitor>();
        builder.Services.AddScoped( sp => sp.GetRequiredService<IActivityMonitor>().ParallelLogger );
        builder.Services.AddStObjMap( TestHelper.Monitor, map );
        var host = builder.Build();
        await host.StartAsync();
        return host;
    }

    // The option requires the "Hosting" feature of its client and the "InProcess" option of the endpoint of the party.
    [TestCase( """ "HttpEndpoint": { "InProcess": true }, """, "true", null )]
    [TestCase( """ "HttpEndpoint": true, """, "true", "the option 'DesktopNgApp' requires the option 'InProcess' of the party feature 'HttpEndpoint' that is not active in the client 'App'." )]
    [TestCase( """ "HttpEndpoint": { "InProcess": true }, """, "false", "the option 'DesktopNgApp' requires the client feature 'Hosting' that is not active in the client 'App'." )]
    public async Task the_requirements_of_the_option_are_checked_by_the_build_Async( string endpoint, string hosting, string? error )
    {
        var section = ImmutableConfigurationSection.CreateFromJson( "ckonf", $$"""
            { "App": { "AppIdentity": { "FullName": "Sample/$Sample", "Local": { {{endpoint}}
              "PartyClient": { "App": { "NgApp": { "DevServerPort": 4200, "DesktopNgApp": true }, "Hosting": {{hosting}} } } } } } }
            """ );
        var configuration = CreateEngineConfiguration();
        configuration.GeneratedAssemblyName = EngineConfiguration.GeneratedAssemblyNamePrefix + DateTime.UtcNow.ToString( ".yMMdHHmsfffff" );
        using( TestHelper.Monitor.CollectTexts( out var texts ) )
        {
            var r = await configuration.RunAsync( TestHelper.Monitor, appContextConfiguration: section );
            if( error == null )
            {
                texts.ShouldNotContain( t => t.Contains( "the option 'DesktopNgApp' requires" ) );
            }
            else
            {
                r.ShouldNotBeNull().Status.ShouldBe( RunStatus.Failed );
                texts.ShouldContain( t => t.Contains( error ) );
            }
        }
    }

    [Test]
    public async Task the_runner_is_the_real_object_of_the_definer_Async()
    {
        var map = await GetMapAsync();
        // CKomposableAppHost finds the runner by its interface.
        map.StObjs.Obtain<IAppHostRunner>().ShouldBeOfType<DesktopNgAppRunner>();
        // The definer is not a real object of the map (its specialization is): the handlers depend on the specialization.
        map.StObjs.Obtain<DesktopHostRunner>().ShouldBeNull();
        map.StObjs.Obtain<DesktopNgAppRunner>().ShouldNotBeNull();
    }

    [Test]
    public async Task the_window_settings_are_read_before_the_host_starts_Async()
    {
        var map = await GetMapAsync();
        // The "AppIdentity" configurable singleton is read by the generated code from the configuration of the startup
        // services.
        var c = new MutableConfigurationSection( "AppIdentity" );
        c["FullName"] = "Sample/$Desktop";
        Declare( c, "MiniApp" );
        c["Local:PartyClient:MiniApp:NgApp:DesktopNgApp:Width"] = "640";
        var startup = new SimpleServiceContainer();
        startup.Add( typeof( IConfiguration ), new ConfigurationBuilder().AddInMemoryCollection( c.AsEnumerable() ).Build() );
        await using var services = map.CreateAutomaticServices( startupServices: startup );
        DesktopNgAppRunner.ReadSettings( TestHelper.Monitor, services.Services ).ShouldBe( new DesktopWindowSettings( "The MiniApp", 640, 800 ) );
    }

    [Test]
    public async Task the_window_shows_its_client_where_the_endpoint_serves_it_Async()
    {
        using var host = await CreateHostAsync( "MiniApp" );
        DesktopNgAppRunner.GetClientUrl( host.Services, out var url ).ShouldBeNull();
        url.ShouldBe( "app://localhost/mini-app/" );
        var server = host.Services.GetRequiredService<HttpEndpointFeatureDriver>().Endpoint.ShouldNotBeNull().GetInProcessServer().ShouldNotBeNull();
        var context = await server.SendAsync( c =>
        {
            c.Request.Method = "GET";
            c.Request.Path = "/mini-app/";
        } );
        (await new StreamReader( context.Response.Body ).ReadToEndAsync()).ShouldBe( "MiniApp" );
        await host.StopAsync();
    }

    [Test]
    public async Task without_its_client_the_window_shows_a_failure_Async()
    {
        using( var host = await CreateHostAsync() )
        {
            DesktopNgAppRunner.GetClientUrl( host.Services, out var url ).ShouldNotBeNull().ShouldStartWith( "No client of the party enables the \"DesktopNgApp\" option" );
            url.ShouldBeNull();
            await host.StopAsync();
        }
        using( var host = await CreateHostAsync( "App", "MiniApp" ) )
        {
            DesktopNgAppRunner.GetClientUrl( host.Services, out var url ).ShouldNotBeNull().ShouldStartWith( "The clients 'App', 'MiniApp' enable the \"DesktopNgApp\" option" );
            url.ShouldBeNull();
            await host.StopAsync();
        }
    }

    #endregion
}
