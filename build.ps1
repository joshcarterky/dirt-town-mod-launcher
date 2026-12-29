$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$csc=Join-Path (Split-Path (Get-Command dotnet).Source) "sdk\$(dotnet --version)\Roslyn\bincore\csc.dll"
$ref="C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$refs='mscorlib','Microsoft.VisualBasic','System','System.Core','System.Net.Http','System.Web.Extensions','System.Xml','System.Xaml','System.Windows.Forms','System.Drawing','WindowsBase','PresentationCore','PresentationFramework','System.IO.Compression.FileSystem' | ForEach-Object {"/reference:$ref\$_.dll"}
if((Get-FileHash Toolbox.bundle).Hash -ne 'aab66fdf2b5aa0a1b4c27e27ea770759a36488aebbb8689ec6e3a266e4960232'){throw 'Unexpected loader archive'}
$refs+="/reference:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\System.IO.Compression.dll"
dotnet $csc /nologo /nostdlib /platform:x64 /target:winexe /optimize+ /win32manifest:app.manifest /win32icon:pit.ico /resource:Toolbox.bundle,Loader.zip /resource:hero.png,hero /resource:LICENSE.txt,license /out:Pitstop.exe @refs Crew.cs Library.cs App.cs Garage.cs Pages.cs Start.cs Updates.cs Packs.cs PackPage.cs Launch.cs Session.cs Toolbox.cs ModUpdates.cs Logs.cs Feedback.cs ImportCheck.cs LocalPlugin.cs ModGuide.cs
if($LASTEXITCODE){throw 'Build failed'}



dotnet $csc /nologo /nostdlib /platform:x64 /target:winexe /optimize+ /win32manifest:app.manifest /win32icon:pit.ico /resource:Toolbox.bundle,Loader.zip /resource:hero.png,hero /resource:LICENSE.txt,license /define:TESTS /out:Tests.exe @refs Crew.cs Library.cs App.cs Garage.cs Pages.cs Start.cs Updates.cs Packs.cs PackPage.cs Launch.cs Session.cs Toolbox.cs ModUpdates.cs Logs.cs Feedback.cs ImportCheck.cs LocalPlugin.cs ModGuide.cs
if($LASTEXITCODE){throw "Test build failed"}
