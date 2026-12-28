$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$csc=Join-Path (Split-Path (Get-Command dotnet).Source) "sdk\$(dotnet --version)\Roslyn\bincore\csc.dll"
$ref="C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$refs='mscorlib','System','System.Core','System.Net.Http','System.Web.Extensions','System.Xml','System.Xaml','System.Windows.Forms','System.Drawing','WindowsBase','PresentationCore','PresentationFramework','System.IO.Compression.FileSystem' | ForEach-Object {"/reference:$ref\$_.dll"}
if((Get-FileHash BigCrew.dll).Hash -ne '574783EA4913FF339BF96FB783371A840F218528B8C506FA47B3CAE93A525B64'){throw "Unexpected 8-player mod payload"}
if((Get-FileHash Toolbox.bundle).Hash -ne '50659bd27e97e59f0cb7c1cbd2d26ce019a962e4ac5ad6dae26f30cdbf9714ee'){throw 'Unexpected Toolbox bundle'}
$refs+='/resource:BigBang.toml,BigBang.toml'
# Optional local build. Keep private plugins out of the public pack.
if($env:PITSTOP_CREW_STATS){
 $pins=@{
  'CrewStats.dll'='190F7150F101ADB2CE01B137E5EDF84AC88E56DD21BDBEF3819F257EF64F0A48'
  'mod.toml'='1A82FF6C4465B8BB81B9D4928989FBA35FD96C4165381D91F67E9B107D204F9D'
 }
 foreach($name in $pins.Keys){
  $path=Join-Path $env:PITSTOP_CREW_STATS $name
  if((Get-FileHash -LiteralPath $path).Hash -ne $pins[$name]){throw "Unexpected Crew Stats file $name"}
  $refs+="/resource:$path,CrewStats.$name"
 }
}
$refs+="/reference:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\System.IO.Compression.dll"
dotnet $csc /nologo /nostdlib /platform:x64 /target:winexe /optimize+ /win32manifest:app.manifest /win32icon:pit.ico /resource:Toolbox.bundle,Toolbox.bundle /resource:hero.png,hero /resource:BigCrew.dll,BigCrew.dll /resource:LICENSE.txt,license /out:Pitstop.exe @refs Crew.cs Library.cs App.cs Garage.cs Pages.cs Start.cs Updates.cs Packs.cs PackPage.cs Launch.cs Session.cs Toolbox.cs ModUpdates.cs
if($LASTEXITCODE){throw 'Build failed'}



dotnet $csc /nologo /nostdlib /platform:x64 /target:winexe /optimize+ /win32manifest:app.manifest /win32icon:pit.ico /resource:Toolbox.bundle,Toolbox.bundle /resource:hero.png,hero /resource:BigCrew.dll,BigCrew.dll /resource:LICENSE.txt,license /define:TESTS /out:Tests.exe @refs Crew.cs Library.cs App.cs Garage.cs Pages.cs Start.cs Updates.cs Packs.cs PackPage.cs Launch.cs Session.cs Toolbox.cs ModUpdates.cs
if($LASTEXITCODE){throw "Test build failed"}
