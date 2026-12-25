# Troca o app em uso pela versao recem-compilada e liga com o Windows.
$ErrorActionPreference='Stop'
$app=$PSScriptRoot; $exe="$app\TelaJogos.exe"
Get-Process TelaJogos -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } | ForEach-Object { Stop-Process -Id $_.Id; $_.WaitForExit(5000) | Out-Null }
if(Test-Path "$app\TelaJogos_novo.exe"){ Move-Item "$app\TelaJogos_novo.exe" $exe -Force }
Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' TelaJogos "`"$exe`" --minimizado"
$r=Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{CommandLine="`"$exe`" --minimizado";CurrentDirectory=$app}
"iniciado: codigo $($r.ReturnValue), PID $($r.ProcessId)"
(Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').TelaJogos
$l=(New-Object -ComObject WScript.Shell).CreateShortcut("$([Environment]::GetFolderPath('Desktop'))\TelaJogos.lnk")
$l.TargetPath=$exe; $l.WorkingDirectory=$app; $l.Description='Ajusta os jogos para a tela em uso'; $l.Save()
"atalho criado: $($l.FullName)"
