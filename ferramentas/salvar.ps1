# Guarda uma copia completa do app (programa, codigo, perfis e originais) em outro disco e confere.
param([string]$Nome='TelaJogos')
$ErrorActionPreference='Stop'
$app=Split-Path $PSScriptRoot; $dest="$([Environment]::GetFolderPath('MyDocuments'))\TelaJogos_backup"
New-Item -ItemType Directory $dest -Force | Out-Null
$zip="$dest\$($Nome)_$(Get-Date -Format yyyyMMdd_HHmmss).zip"; $tmp=Join-Path $env:TEMP "tj_$(Get-Random)"
New-Item -ItemType Directory $tmp | Out-Null
Get-ChildItem $app -Exclude cortina.txt,turbo_aberto.txt | Copy-Item -Destination $tmp -Recurse # estes dois somem e voltam sozinhos
Compress-Archive "$tmp\*" $zip
Add-Type -AssemblyName System.IO.Compression.FileSystem
$z=[IO.Compression.ZipFile]::OpenRead($zip); $n=@($z.Entries|Where-Object{$_.Name}).Count; $z.Dispose()
$m=@(Get-ChildItem $tmp -Recurse -File).Count; Remove-Item $tmp -Recurse -Force
if($n -ne $m){ throw "copia incompleta: $n de $m" }
"salvo: $zip ($n arquivos, $([math]::Round((Get-Item $zip).Length/1KB)) KB)"
