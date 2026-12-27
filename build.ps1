$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$csc=Join-Path (Split-Path (Get-Command dotnet).Source) "sdk\$(dotnet --version)\Roslyn\bincore\csc.dll"
$ref="C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$refs='mscorlib','System','System.Core','System.Net.Http','System.Web.Extensions','System.Xml','System.Xaml','System.Windows.Forms','System.Drawing','WindowsBase','PresentationCore','PresentationFramework','System.IO.Compression.FileSystem' | ForEach-Object {"/reference:$ref\$_.dll"}
if((Get-FileHash BigCrew.dll).Hash -ne '574783EA4913FF339BF96FB783371A840F218528B8C506FA47B3CAE93A525B64'){throw "Unexpected 8-player mod payload"}
if((Get-FileHash Toolbox.bundle).Hash -ne '50659bd27e97e59f0cb7c1cbd2d26ce019a962e4ac5ad6dae26f30cdbf9714ee'){throw 'Unexpected Toolbox bundle'}
$refs+='/resource:BigBang.toml,BigBang.toml'
$refs+="/reference:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\System.IO.Compression.dll"
dotnet $csc /nologo /nostdlib /platform:x64 /target:winexe /optimize+ /win32manifest:app.manifest /win32icon:pit.ico /resource:Toolbox.bundle,Toolbox.bundle /resource:hero.png,hero /resource:BigCrew.dll,BigCrew.dll /resource:LICENSE.txt,license /out:Pitstop.exe @refs Crew.cs Library.cs App.cs Garage.cs Pages.cs Start.cs Updates.cs Packs.cs PackPage.cs Launch.cs Session.cs Toolbox.cs ModUpdates.cs
if($LASTEXITCODE){throw 'Build failed'}



dotnet $csc /nologo /nostdlib /platform:x64 /target:winexe /optimize+ /win32manifest:app.manifest /win32icon:pit.ico /resource:Toolbox.bundle,Toolbox.bundle /resource:hero.png,hero /resource:BigCrew.dll,BigCrew.dll /resource:LICENSE.txt,license /define:TESTS /out:Tests.exe @refs Crew.cs Library.cs App.cs Garage.cs Pages.cs Start.cs Updates.cs Packs.cs PackPage.cs Launch.cs Session.cs Toolbox.cs ModUpdates.cs
if($LASTEXITCODE){throw "Test build failed"}
