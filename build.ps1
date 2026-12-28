[CmdletBinding()]
param(
    [string]$Destination = (Join-Path $PSScriptRoot 'dist'),
    [switch]$RunTests
)

$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The 64-bit Windows .NET Framework C# compiler is required.'
}

$output = [IO.Path]::GetFullPath($Destination)
New-Item -ItemType Directory -Force -Path $output | Out-Null
$app = Join-Path $output 'DataLens.exe'
$icon = Join-Path $output 'DataLens.ico'
$sample = Join-Path $PSScriptRoot 'examples\retail_orders.csv'
$sourceRoot = Join-Path $PSScriptRoot 'src\DataLens'
$styles = Join-Path $sourceRoot 'UI\Styles.xaml'
& (Join-Path $PSScriptRoot 'scripts\New-AppIcon.ps1') -Path $icon

$sourceFiles = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter '*.cs' -File |
    Sort-Object FullName | ForEach-Object { $_.FullName })
$references = @('WindowsBase', 'PresentationCore', 'PresentationFramework') |
    ForEach-Object { "/reference:$framework\WPF\$_.dll" }
$options = @(
    '/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/codepage:65001',
    '/reference:System.IO.Compression.dll', '/reference:System.IO.Compression.FileSystem.dll',
    '/reference:System.Xml.Linq.dll', '/reference:System.Xaml.dll',
    "/win32icon:$icon", "/resource:$icon,app.ico",
    "/resource:$styles,Styles.xaml", "/resource:$sample,sample.csv"
)

& $compiler @options @references '/main:DataLens.Program' "/out:$app" @sourceFiles
if ($LASTEXITCODE -ne 0) { throw 'Application compilation failed.' }
Write-Output $app

if ($RunTests) {
    $runner = Join-Path $output 'DataLens.Tests.exe'
    $testSource = Join-Path $PSScriptRoot 'tests\SmokeTests.cs'
    & $compiler @options @references '/main:DataLens.MainWindow' "/out:$runner" @sourceFiles $testSource
    if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
    $results = Join-Path $output 'checks'
    $fixture = Join-Path $PSScriptRoot 'tests\fixtures\persian_sales.xlsx'
    $testArguments = @(('"' + $results + '"'), ('"' + $fixture + '"'))
    $process = Start-Process -FilePath $runner -ArgumentList $testArguments -WindowStyle Hidden -Wait -PassThru
    if ($process.ExitCode -ne 0) {
        $failure = Join-Path $results 'failure.txt'
        if (Test-Path -LiteralPath $failure) { Get-Content -LiteralPath $failure }
        throw "Smoke tests failed with exit code $($process.ExitCode)."
    }
    Get-Content -LiteralPath (Join-Path $results 'checks.txt')
}
