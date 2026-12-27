# Botao PS so na Steam + gravacao da Game Bar sob demanda. Guarda o estado anterior.
$ErrorActionPreference='Stop'
$b="$(Split-Path (Split-Path $PSScriptRoot))\backup_gamebar_$(Get-Date -Format yyyyMMdd_HHmmss)"; New-Item -ItemType Directory $b | Out-Null
reg export HKCU\Software\Microsoft\GameBar "$b\gamebar.reg" /y | Out-Null
reg export HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR "$b\gamedvr.reg" /y | Out-Null
reg export HKCU\System\GameConfigStore "$b\gameconfigstore.reg" /y | Out-Null
$g='HKCU:\Software\Microsoft\GameBar'; $d='HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR'; $c='HKCU:\System\GameConfigStore'
Set-ItemProperty $g UseNexusForGameBarEnabled 0 -Type DWord      # botao do controle nao abre a Game Bar
Set-ItemProperty $d AppCaptureEnabled 1 -Type DWord              # permite gravar quando pedir
Set-ItemProperty $c GameDVR_Enabled 1 -Type DWord
Set-ItemProperty $d HistoricalCaptureEnabled 0 -Type DWord       # gravacao continua desligada
Set-ItemProperty $d VideoEncodingFrameRateMode 1 -Type DWord     # 60 quadros
"backup: $b"
reg query HKCU\Software\Microsoft\GameBar /v UseNexusForGameBarEnabled
reg query HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR
reg query HKCU\System\GameConfigStore /v GameDVR_Enabled
