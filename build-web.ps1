$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $fw "csc.exe"
$outExe = Join-Path $root "GamePriceCompareWeb.exe"

$refs = @(
    (Join-Path $fw "WPF\PresentationCore.dll"),
    (Join-Path $fw "WPF\WindowsBase.dll"),
    (Join-Path $fw "System.Xaml.dll"),
    (Join-Path $fw "System.Net.Http.dll"),
    (Join-Path $fw "System.Web.Extensions.dll"),
    (Join-Path $fw "System.Core.dll")
)

$sources = @(
    (Join-Path $root "src\Models.cs"),
    (Join-Path $root "src\FavoritesStore.cs"),
    (Join-Path $root "src\ApiClients.cs"),
    (Join-Path $root "src\SearchRanking.cs"),
    (Join-Path $root "src\PlatformClients.cs"),
    (Join-Path $root "src\RecommendationEngine.cs"),
    (Join-Path $root "src\WebServer.cs")
)

$args = @(
    "/nologo",
    "/target:exe",
    "/optimize+",
    "/platform:anycpu",
    "/out:$outExe"
)
foreach ($r in $refs) { $args += "/r:$r" }
$args += $sources

Write-Host "Building GamePriceCompareWeb.exe..."
& $csc $args
if ($LASTEXITCODE -ne 0) {
    throw "Web server build failed with exit code $LASTEXITCODE"
}
Write-Host "Built successfully: $outExe"
