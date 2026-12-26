# SlideTimer per-user installer. No administrator or Office macro security changes.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$progId = 'SlideTimer.Connect'
$clsid = '{8F10C99A-9F55-47D3-B757-710C6A62BD4B}'
$category = '{62C8FE65-4EBB-45E7-B440-6E39B2CDBF29}'
$class = 'SlideTimer.Connect'
$base = Join-Path $env:LOCALAPPDATA 'SlideTimer'
$stage = Join-Path ([System.IO.Path]::GetTempPath()) ('SlideTimer-' + [Guid]::NewGuid().ToString('N'))
function Set-Values($root, [string]$path, [hashtable]$values) {
    $key = $root.CreateSubKey($path)
    try {
        foreach ($name in $values.Keys) {
            if ($values[$name] -is [int]) { $key.SetValue($name,$values[$name],[Microsoft.Win32.RegistryValueKind]::DWord) }
            else { $key.SetValue($name,[string]$values[$name],[Microsoft.Win32.RegistryValueKind]::String) }
        }
    } finally { $key.Dispose() }
}
function Get-Views {
    if ([Environment]::Is64BitOperatingSystem) {
        return @([Microsoft.Win32.RegistryView]::Registry64,[Microsoft.Win32.RegistryView]::Registry32)
    }
    return @([Microsoft.Win32.RegistryView]::Registry32)
}
function Remove-Registration {
    foreach ($view in (Get-Views)) {
        $root = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser,$view)
        try {
            foreach ($path in @("Software\Microsoft\Office\PowerPoint\Addins\$progId","Software\Classes\CLSID\$clsid","Software\Classes\$progId")) {
                $root.DeleteSubKeyTree($path,$false)
            }
        } finally { $root.Dispose() }
    }
}
try {
    if ($env:OS -ne 'Windows_NT') { throw 'Windows is required.' }
    if (Get-Process POWERPNT -ErrorAction SilentlyContinue) { throw 'Close all PowerPoint windows (save your work first), then run Install.cmd again.' }
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
    if ([Environment]::Is64BitOperatingSystem) {
        $fw64 = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
        if (Test-Path (Join-Path $fw64 'csc.exe')) { $framework = $fw64 }
    }
    $csc = Join-Path $framework 'csc.exe'
    if (!(Test-Path $csc)) { throw 'The .NET Framework 4.x C# compiler is missing. Enable/install .NET Framework 4.8 through Windows or your IT administrator.' }
    New-Item -ItemType Directory -Path $stage -Force | Out-Null
    $dll = Join-Path $stage 'SlideTimer.dll'
    $tests = Join-Path $stage 'SlideTimer.CoreTests.exe'
    $sources = @((Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' | Sort-Object Name).FullName)
    $refs = @('System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','Microsoft.CSharp.dll') | ForEach-Object { '/reference:' + (Join-Path $framework $_) }
    Write-Host '[1/4] Building SlideTimer locally...'
    & $csc /nologo /target:library /platform:anycpu /optimize+ /codepage:65001 "/out:$dll" @refs @sources
    if ($LASTEXITCODE -ne 0 -or !(Test-Path $dll)) { throw 'C# build failed. Nothing has been registered.' }
    Write-Host '[2/4] Running timer-core unit tests...'
    & $csc /nologo /target:exe /platform:anycpu /codepage:65001 "/out:$tests" (Join-Path $PSScriptRoot 'src\TimerCore.cs') (Join-Path $PSScriptRoot 'tests\CoreTests.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Test build failed. Nothing has been registered.' }
    & $tests
    if ($LASTEXITCODE -ne 0) { throw 'Timer-core tests failed. Nothing has been registered.' }
    Write-Host '[3/4] Copying and registering for this Windows user...'
    New-Item -ItemType Directory -Path $base -Force | Out-Null
    $installed = Join-Path $base 'SlideTimer.dll'
    $wasInstalled = Test-Path $installed
    Copy-Item -LiteralPath $dll -Destination $installed -Force
    $assembly = [Reflection.AssemblyName]::GetAssemblyName($installed)
    $version = $assembly.Version.ToString()
    $codebase = ([System.Uri]::new($installed)).AbsoluteUri
    $entries = @{ ''='mscoree.dll'; 'ThreadingModel'='Both'; 'Class'=$class; 'Assembly'=$assembly.FullName; 'RuntimeVersion'='v4.0.30319'; 'CodeBase'=$codebase }
    try {
        foreach ($view in (Get-Views)) {
            $root = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser,$view)
            try {
                $prefix = "Software\Classes\CLSID\$clsid"
                Set-Values $root $prefix @{ ''=$class }
                Set-Values $root "$prefix\InprocServer32" $entries
                Set-Values $root "$prefix\InprocServer32\$version" $entries
                Set-Values $root "$prefix\ProgID" @{ ''=$progId }
                Set-Values $root "$prefix\Implemented Categories\$category" @{}
                Set-Values $root "Software\Classes\$progId" @{ ''='SlideTimer PowerPoint Add-in' }
                Set-Values $root "Software\Classes\$progId\CLSID" @{ ''=$clsid }
                Set-Values $root "Software\Microsoft\Office\PowerPoint\Addins\$progId" @{ 'FriendlyName'='SlideTimer'; 'Description'='Section countdown for PowerPoint'; 'LoadBehavior'=3 }
            } finally { $root.Dispose() }
        }
        Write-Host '[4/4] Checking COM activation...'
        $instance = New-Object -ComObject $progId
        if ($null -eq $instance) { throw 'COM activation returned no object.' }
        if ([Runtime.InteropServices.Marshal]::IsComObject($instance)) {
            [void][Runtime.InteropServices.Marshal]::ReleaseComObject($instance)
        }
    } catch {
        if (!$wasInstalled) { Remove-Registration }
        throw
    }
    Write-Host ''
    Write-Host 'Installed. Open desktop PowerPoint and look for the SlideTimer / presentation timer tab.' -ForegroundColor Green
    Write-Host ('Installed DLL: ' + $installed)
    Write-Host 'Before a real presentation, verify the timer on the actual audience display.'
    exit 0
} catch {
    Write-Host ('Installation failed: ' + $_.Exception.Message) -ForegroundColor Red
    exit 1
} finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue }
}
