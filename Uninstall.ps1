[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
try {
    if (Get-Process POWERPNT -ErrorAction SilentlyContinue) { throw 'Save and close all PowerPoint windows, then run Uninstall.cmd again.' }
    $progId='SlideTimer.Connect'
    $clsid='{8F10C99A-9F55-47D3-B757-710C6A62BD4B}'
    $views=@([Microsoft.Win32.RegistryView]::Registry32)
    if ([Environment]::Is64BitOperatingSystem) { $views+= [Microsoft.Win32.RegistryView]::Registry64 }
    foreach ($view in $views) {
        $root=[Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser,$view)
        try {
            foreach ($path in @("Software\Microsoft\Office\PowerPoint\Addins\$progId","Software\Classes\CLSID\$clsid","Software\Classes\$progId")) {
                $root.DeleteSubKeyTree($path,$false)
            }
        } finally { $root.Dispose() }
    }
    $dll=Join-Path $env:LOCALAPPDATA 'SlideTimer\SlideTimer.dll'
    if (Test-Path -LiteralPath $dll) { Remove-Item -LiteralPath $dll -Force }
    Write-Host 'SlideTimer has been unregistered. PPT files and their saved timer configurations were not changed.' -ForegroundColor Green
    Write-Host 'The optional local log in %LOCALAPPDATA%\SlideTimer is retained; you may delete it.'
    exit 0
} catch {
    Write-Host ('Uninstall failed: ' + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
