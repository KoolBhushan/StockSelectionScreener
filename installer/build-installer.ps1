param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $root "publish\win-x64"
$distDir = Join-Path $root "dist"

Write-Host "Publishing self-contained win-x64 v$Version..." -ForegroundColor Cyan
dotnet publish (Join-Path $root "src\FundamentalScreener.Presentation.Wpf\FundamentalScreener.Presentation.Wpf.csproj") `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    -p:Version=$Version `
    -o $publishDir

New-Item -ItemType Directory -Force -Path $distDir | Out-Null
$zipPath = Join-Path $distDir "FundamentalScreener-win-x64-v$Version.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path "$publishDir\*" -DestinationPath $zipPath
Write-Host "Created portable zip: $zipPath" -ForegroundColor Green

$iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
if (-not (Test-Path $iscc)) {
    $iscc = "ISCC.exe"
}

if (Get-Command $iscc -ErrorAction SilentlyContinue) {
    Write-Host "Building Inno Setup installer..." -ForegroundColor Cyan
    & $iscc "/DAppVersion=$Version" "/DPublishDir=$publishDir" "/DOutputDir=$distDir" (Join-Path $PSScriptRoot "FundamentalScreener.iss")
    Write-Host "Installer created in $distDir" -ForegroundColor Green
} else {
    Write-Warning "Inno Setup 6 (ISCC.exe) not found locally. Portable ZIP was created; run GitHub Actions release workflow or install Inno Setup 6 to build the .exe installer."
}
