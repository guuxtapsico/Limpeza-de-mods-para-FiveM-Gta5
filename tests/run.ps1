$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath $framework)) {
    $framework = Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319'
}
$source = Join-Path (Split-Path -Parent $PSScriptRoot) 'src\Cleaner.cs'
$suite = Join-Path $PSScriptRoot 'CleanerTests.cs'
$parent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
$name = 'GXTest-' + [guid]::NewGuid().ToString('N')
$dir = Join-Path $parent $name
$runner = Join-Path $dir 'Tests.exe'
$link = Join-Path $dir 'GTA\mods'
$outside = Join-Path $dir 'outside'
New-Item -ItemType Directory -Path $dir | Out-Null
try {
    New-Item -ItemType Directory -Path $outside, (Join-Path $dir 'GTA') | Out-Null
    New-Item -ItemType Junction -Path $link -Target $outside | Out-Null
    & (Join-Path $framework 'csc.exe') /nologo /codepage:65001 /reference:Microsoft.CSharp.dll /out:"$runner" $source $suite
    if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar os testes" }
    & $runner $dir
    if ($LASTEXITCODE -ne 0) { throw "Falha nos testes" }
}
finally {
    $absolute = (Resolve-Path -LiteralPath $dir).ProviderPath
    if ($absolute -ne (Join-Path $parent $name) -or $name -notmatch '^GXTest-[0-9a-f]{32}$') { throw 'Diretorio inesperado' }
    if (Test-Path -LiteralPath $link) { [IO.Directory]::Delete($link, $false) }
    Remove-Item -LiteralPath $absolute -Recurse -Force
}
