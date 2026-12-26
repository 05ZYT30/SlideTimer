$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$cc="$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$files=@("Install.ps1","Uninstall.ps1","tests/CoreTests.cs") + @(Get-ChildItem src/*.cs | ForEach-Object { "src/"+$_.Name })
$resources=@($files | ForEach-Object { "/resource:$_,$_" })
New-Item -ItemType Directory -Force dist | Out-Null
& $cc /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /out:dist\SlideTimer-Setup.exe @resources setup\Setup.cs
if($LASTEXITCODE){throw "Build failed"}
$p=Start-Process dist\SlideTimer-Setup.exe -ArgumentList "--check" -WindowStyle Hidden -PassThru -Wait
if($p.ExitCode){throw "Resource extraction failed"}
Get-FileHash dist\SlideTimer-Setup.exe
