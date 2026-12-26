$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$csc=Join-Path (Split-Path (Get-Command dotnet).Source) "sdk\$(dotnet --version)\Roslyn\bincore\csc.dll"
$ref="C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$refs='mscorlib','System','System.Core','System.Net.Http','System.Web.Extensions','System.Xml','System.Xaml','System.Windows.Forms','System.Drawing','WindowsBase','PresentationCore','PresentationFramework','System.IO.Compression.FileSystem' | ForEach-Object {"/reference:$ref\$_.dll"}
if((Get-FileHash BigCrew.dll).Hash -ne '51C9C6AB35994364AE1CF87F688F2936C4CF238C8ED0212DB348280D48E3BC55'){throw "Unexpected Big Crew payload"}
$refs+="/reference:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\System.IO.Compression.dll"
dotnet $csc /nologo /nostdlib /platform:x64 /target:winexe /optimize+ /win32manifest:app.manifest /win32icon:pit.ico /resource:hero.png,hero /resource:BigCrew.dll,BigCrew.dll /resource:LICENSE.txt,license /out:Pitstop.exe @refs Crew.cs Library.cs App.cs Garage.cs Pages.cs Start.cs Updates.cs Packs.cs PackPage.cs Launch.cs Session.cs
if($LASTEXITCODE){throw 'Build failed'}



dotnet $csc /nologo /nostdlib /platform:x64 /target:winexe /optimize+ /win32manifest:app.manifest /win32icon:pit.ico /resource:hero.png,hero /resource:BigCrew.dll,BigCrew.dll /resource:LICENSE.txt,license /define:TESTS /out:Tests.exe @refs Crew.cs Library.cs App.cs Garage.cs Pages.cs Start.cs Updates.cs Packs.cs PackPage.cs Launch.cs Session.cs
if($LASTEXITCODE){throw "Test build failed"}
