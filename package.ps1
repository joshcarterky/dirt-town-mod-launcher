param([switch]$SmokeTest)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& .\build.ps1
$iscc=@("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe","$env:ProgramFiles\Inno Setup 6\ISCC.exe",([Environment]::GetFolderPath("ProgramFilesX86")+"\Inno Setup 6\ISCC.exe")) | Where-Object {Test-Path $_} | Select-Object -First 1
if(!$iscc){throw "Inno Setup 6 is required"}
& $iscc /Q Setup.iss
if($LASTEXITCODE){throw "Installer compilation failed"}
Compress-Archive -LiteralPath Pitstop.exe,README.txt,LICENSE.txt -DestinationPath dist\Pitstop-Portable-x64.zip -Force
Get-FileHash dist\Pitstop-Setup-x64.exe,dist\Pitstop-Portable-x64.zip | ForEach-Object {$_.Hash+"  "+(Split-Path $_.Path -Leaf)} | Set-Content dist\SHA256SUMS.txt -Encoding ascii
if($SmokeTest){
 & $iscc /Q /DSmokeTest Setup.iss
 if($LASTEXITCODE){throw "Test installer compilation failed"}
 $dir=Join-Path $PSScriptRoot ("dist\smoke-"+[guid]::NewGuid().ToString("N"))
 $argsList=@('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/NOICONS','/TASKS=""',('/DIR="'+$dir+'"'))
 foreach($pass in 1,2){
  $p=Start-Process -FilePath .\dist\Setup-Test.exe -ArgumentList $argsList -WindowStyle Hidden -Wait -PassThru
  if($p.ExitCode -ne 0 -or (Get-FileHash "$dir\Pitstop.exe").Hash -ne (Get-FileHash Pitstop.exe).Hash){throw "Install test failed"}
  "PASS installer pass $pass"
 }
 if(!(Test-Path "$dir\Docs\README.txt") -or !(Test-Path "$dir\Docs\LICENSE.txt") -or (Get-ChildItem $dir -File).Count -ne 1){throw "Unexpected install layout"}
 "PASS only Pitstop.exe at root, Docs and Uninstall separated"
 $p=Start-Process -FilePath "$dir\Uninstall\unins000.exe" -ArgumentList '/VERYSILENT','/NORESTART','/SUPPRESSMSGBOXES' -WindowStyle Hidden -Wait -PassThru
 if($p.ExitCode -ne 0 -or (Test-Path "$dir\Pitstop.exe")){throw "Uninstall test failed"}
 "PASS uninstall"
}
