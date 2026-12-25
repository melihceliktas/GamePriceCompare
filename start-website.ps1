$root = Split-Path -Parent $MyInvocation.MyCommand.Path

$exe = Join-Path $root "GamePriceCompareWeb.exe"

if (-not (Test-Path $exe)) {
    & (Join-Path $root "build-web.ps1")
}

& $exe
