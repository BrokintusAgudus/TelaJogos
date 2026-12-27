# Espera Overwatch e LoL fecharem, instala a versao nova e guarda uma copia.
param([string]$Nome='TelaJogos_v9')
"Esperando o jogo fechar para atualizar o TelaJogos. Pode minimizar."
while(Get-Process Overwatch,'League of Legends' -ErrorAction SilentlyContinue){ Start-Sleep 5 }
Start-Sleep 12
$log="$(Split-Path $PSScriptRoot)\instalacao.txt"
& "$(Split-Path $PSScriptRoot)\instalar.ps1" *>&1 | Tee-Object $log
Start-Sleep 5
Get-Process TelaJogos | Select-Object Id,StartTime,Responding,Path | Format-List | Out-String | Tee-Object $log -Append
& "$PSScriptRoot\salvar.ps1" -Nome $Nome *>&1 | Tee-Object $log -Append
"PRONTO" | Tee-Object $log -Append
