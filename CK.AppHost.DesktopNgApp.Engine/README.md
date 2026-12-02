# CK.AppHost.DesktopNgApp.Engine

The engine of [CK.AppHost.DesktopNgApp](../CK.AppHost.DesktopNgApp/README.md) (its `[assembly: RequiredEngine]`): the
build of a desktop application.

A desktop application opens no port: its endpoint is in process (the "InProcess" option of the "HttpEndpoint" feature,
[CK.AppIdentity.HttpEndpoint.InProcess](https://github.com/signature-opensource/CK-AspNet/blob/stable/CK.AppIdentity.HttpEndpoint.InProcess/README.md)).
The deployment that makes the App a desktop application writes it, with the "DesktopNgApp" option of its client.

`DesktopNgAppAppBuilderContributor` (an App builder contributor) finds the clients whose "NgApp" feature enables the
"DesktopNgApp" option (`AppIdentityAppBuilderContributor.DeclaredClient.IsOptionEnabled`) and:

- checks that the endpoint of their party is in process: `"AppIdentity:Local:HttpEndpoint:InProcess": true` in the
  configuration of their App (`DesktopNgAppAppBuilderContributor.InProcessPath`; or in a `"Defaults"` above the
  `"Local"`): otherwise, it is a build error;
- refuses two clients of an App with the option: the window shows one client.
