# CK.AppHost.DesktopNgApp.Engine

The engine of [CK.AppHost.DesktopNgApp](../CK.AppHost.DesktopNgApp/README.md) (its `[assembly: RequiredEngine]`): the
build of a desktop application.

A desktop application opens no port: its endpoint is in process (the "InProcess" option of the "HttpEndpoint" feature,
[CK.AppIdentity.HttpEndpoint.InProcess](https://github.com/signature-opensource/CK-AspNet/blob/stable/CK.AppIdentity.HttpEndpoint.InProcess/README.md)).
The deployment that makes the App a desktop application writes it, with the "DesktopNgApp" option of its client. The
option requires it (`[Requires<InProcessHttpEndpointOption>]`): the check of the configuration of the parties
(CK.AppIdentity.PartyClient.Engine) makes its absence a build error.

`DesktopNgAppAppBuilderContributor` (an App builder contributor) finds the clients whose "NgApp" feature enables the
"DesktopNgApp" option (`PartyClientAppBuilderContributor.DeclaredClient.IsOptionEnabled`) and refuses two clients of an App with the option: the
window shows one client.
