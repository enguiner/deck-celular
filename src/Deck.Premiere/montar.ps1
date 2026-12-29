# Gera o plugin do Premiere: um .ccx é um ZIP com o manifesto na raiz.
# Uso: powershell -ExecutionPolicy Bypass -File src/Deck.Premiere/montar.ps1
$ErrorActionPreference = 'Stop'
$destino = Join-Path (Split-Path (Split-Path $PSScriptRoot)) 'publicado\Deck para Premiere.ccx'
New-Item -ItemType Directory -Force (Split-Path $destino) | Out-Null
if (Test-Path $destino) { Remove-Item $destino }
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$pacote = [IO.Compression.ZipFile]::Open($destino, 'Create')
foreach ($nome in 'manifest.json', 'index.html', 'agulha.js', 'ligacao.js', 'index.js') {
  [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($pacote, (Join-Path $PSScriptRoot $nome), $nome)
}
$pacote.Dispose()
$destino
