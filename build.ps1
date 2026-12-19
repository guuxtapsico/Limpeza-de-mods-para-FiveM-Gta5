$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$sources = Get-ChildItem -LiteralPath (Join-Path $projectRoot "src") -Filter "*.cs" | ForEach-Object { $_.FullName }
$view = Join-Path $projectRoot "src\Main.xaml"
$assets = Join-Path $projectRoot "assets"
$icon = Join-Path $assets "GXCleaner.ico"
$dist = Join-Path $projectRoot "dist"
$out = Join-Path $dist "GX Limpeza.exe"

# Imagens embutidas no .exe (arquivo, nome usado no codigo)
$images = @(
    @("fivem.png", "GXFiveM"),
    @("gtav.jpg", "GXGta"),
    @("gx-logo.png", "GXLogo")
)

New-Item -ItemType Directory -Force -Path $dist | Out-Null

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $csc)) {
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}

if (-not (Test-Path -LiteralPath $csc)) {
    throw "csc.exe do .NET Framework nao encontrado."
}

$wpf = Join-Path (Split-Path -Parent $csc) "WPF"
$resources = @("/resource:$icon,GXCleanerIcon", "/resource:$view,Main.xaml")
foreach ($image in $images) {
    $path = Join-Path $assets $image[0]
    if (-not (Test-Path -LiteralPath $path)) { throw "Imagem nao encontrada: $path" }
    $resources += "/resource:$path,$($image[1])"
}

& $csc `
    /nologo `
    /codepage:65001 `
    /target:winexe `
    /platform:anycpu `
    /win32icon:"$icon" `
    /out:"$out" `
    /reference:System.Windows.Forms.dll `
    /optimize+ `
    /reference:System.Xaml.dll `
    /reference:"$wpf\WindowsBase.dll" `
    /reference:"$wpf\PresentationCore.dll" `
    /reference:"$wpf\PresentationFramework.dll" `
    /reference:"$wpf\UIAutomationTypes.dll" `
    /reference:System.Drawing.dll `
    /reference:Microsoft.CSharp.dll `
    $resources `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "A compilacao falhou."
}

Write-Host "Build concluido: $out" -ForegroundColor Green
