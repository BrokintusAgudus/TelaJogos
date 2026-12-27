# Testes que nao dependem dos jogos nem das telas deste PC: rodam em qualquer Windows, inclusive no GitHub Actions.
param([string]$Exe='TelaJogos.exe')
$app=Split-Path $PSScriptRoot; $r="$app\resultado"; New-Item -ItemType Directory -Force $r,"$r\geral","$r\passeio","$r\fluidez" | Out-Null; $falhas=0
$so=Get-CimInstance Win32_OperatingSystem; "$($so.Caption) $($so.Version) $env:PROCESSOR_ARCHITECTURE"; (Get-CimInstance Win32_VideoController).Name
function Roda($nome,$espera,$argumentos){ $h=Get-Date; $p=Start-Process "$app\$Exe" -ArgumentList $argumentos -PassThru; $null=$p.Handle; if(-not $p.WaitForExit($espera*1000)){ $p.Kill(); $script:falhas++; "FALHOU  $nome passou de $espera s"; return }; "$nome terminou em $([int]((Get-Date)-$h).TotalSeconds) s, codigo $($p.ExitCode)"; if($p.ExitCode){ $script:falhas++ } }
# Estes leem a Steam, a placa de video e a rede de um PC de verdade: numa maquina virtual nao ha o que ler.
$soNoPC='meta: leu este PC','lojas: a Steam deste PC aparece','espaco: leu a memoria da placa por programa','longe: leu este PC'
function Conta($nome,$arq){ if(-not (Test-Path $arq)){ $script:falhas++; "FALHOU  $nome nao gravou o resultado"; return }; $l=Get-Content $arq -Encoding UTF8; $todos=@($l | Where-Object { $_ -cmatch '^FALHOU' }); $ruim=@($todos | Where-Object { $soNoPC -notcontains ($_ -replace '^FALHOU\s+','') }); "$nome`: $(@($l | Where-Object { $_ -cmatch '^PASSOU' }).Count) passaram, $($ruim.Count) falharam, $($todos.Count-$ruim.Count) sem como testar aqui"; $ruim; $script:falhas+=$ruim.Count }
Roda 'geral' 300 @('--geral',"`"$r\geral`""); Conta 'geral' "$r\geral\geral.txt"
Roda 'troca de tela' 60 @('--auto',"`"$r\auto.txt`""); Conta 'troca de tela' "$r\auto.txt"
Roda 'telas do console' 400 @('--passeio',"`"$r\passeio`""); Conta 'telas do console' "$r\passeio\passeio.txt"; "imagens: $(@(Get-ChildItem "$r\passeio" -Filter *.png).Count)"
Roda 'fluidez' 240 @('--fluidez',"`"$r\fluidez`"",'normal'); if(Test-Path "$r\fluidez\fluidez.txt"){ Get-Content "$r\fluidez\fluidez.txt" -Encoding UTF8 } else { $falhas++; 'FALHOU  fluidez nao gravou o resultado' }
if($falhas){ "$falhas problema(s)"; exit 1 }; 'tudo certo'
