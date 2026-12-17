param(
    [switch]$Tests
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw 'C# compiler (csc.exe, .NET Framework 4.x) was not found.'
}

$refs = @(
    'System.dll',
    'System.Core.dll',
    'System.Drawing.dll',
    'System.Windows.Forms.dll'
)

function Invoke-Csc {
    param(
        [string]$Target,
        [string]$Output,
        [string[]]$Sources,
        [string]$Icon,
        [string]$Manifest
    )
    $compilerArgs = New-Object System.Collections.Generic.List[string]
    $compilerArgs.Add('/nologo')
    $compilerArgs.Add(('/target:' + $Target))
    $compilerArgs.Add('/platform:anycpu')
    $compilerArgs.Add('/optimize+')
    $compilerArgs.Add('/debug-')
    $compilerArgs.Add('/langversion:5')
    if ($Icon) { $compilerArgs.Add('/win32icon:' + $Icon) }
    if ($Manifest) { $compilerArgs.Add('/win32manifest:' + $Manifest) }
    $compilerArgs.Add('/out:' + $Output)
    foreach ($ref in $refs) { $compilerArgs.Add('/reference:' + $ref) }
    foreach ($src in $Sources) { $compilerArgs.Add($src) }
    & $csc $compilerArgs.ToArray()
    if ($LASTEXITCODE -ne 0) {
        throw "Compilation failed with exit code $LASTEXITCODE"
    }
}

$sources = @(Get-ChildItem (Join-Path $root 'src') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
$outExe = Join-Path $root 'AutoClicker.exe'
Invoke-Csc -Target 'winexe' -Output $outExe -Sources $sources -Icon (Join-Path $root 'assets\icon.ico') -Manifest (Join-Path $root 'app.manifest')
Write-Output "Built $outExe ($([math]::Round((Get-Item $outExe).Length / 1KB)) KB)"

if ($Tests) {
    $testDir = Join-Path $root 'tests'
    $targetExe = Join-Path $testDir 'ClickTarget.exe'
    $targetSources = @(
        (Join-Path $root 'src\Native.cs'),
        (Join-Path $root 'src\Theme.cs'),
        (Join-Path $testDir 'ClickTarget.cs'),
        (Join-Path $testDir 'ClickTargetMain.cs')
    )
    Invoke-Csc -Target 'winexe' -Output $targetExe -Sources $targetSources -Icon (Join-Path $root 'assets\icon.ico') -Manifest (Join-Path $root 'app.manifest')
    Write-Output "Built $targetExe"

    $testsExe = Join-Path $testDir 'EngineTests.exe'
    $engineSources = @(
        (Join-Path $root 'src\Native.cs'),
        (Join-Path $root 'src\ClickEngine.cs'),
        (Join-Path $root 'src\Theme.cs'),
        (Join-Path $root 'src\Controls.cs'),
        (Join-Path $root 'src\AppSettings.cs'),
        (Join-Path $testDir 'ClickTarget.cs'),
        (Join-Path $testDir 'EngineTests.cs')
    )
    Invoke-Csc -Target 'exe' -Output $testsExe -Sources $engineSources -Icon '' -Manifest ''
    Write-Output "Built $testsExe"
}
