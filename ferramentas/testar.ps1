# Compila e testa o app so com COPIAS dos arquivos dos jogos.
param([string]$Saida='TelaJogos_novo.exe',[string]$Parte='tudo',[switch]$SemCompilar) # Parte: arquivos, resto ou tudo
$ErrorActionPreference='Stop'; $env:TELAJOGOS_IDIOMA='pt'
$app=Split-Path $PSScriptRoot; $exe="$app\$Saida"
if(-not $SemCompilar){ & "$app\compilar.ps1" -Saida $Saida }
# as pastas de teste com mais de 3 horas saem: cada uma ocupa uns 50 MB
Get-ChildItem -LiteralPath $env:TEMP -Directory -Filter 'telajogos_*' | Where-Object { $_.Name -match '^telajogos_\d+$' -and $_.LastWriteTime -lt (Get-Date).AddHours(-3) } | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
$t=Join-Path $env:TEMP "telajogos_$(Get-Random)"; $j="$t\jogos"; New-Item -ItemType Directory $j | Out-Null
# o proprio app diz onde esta a configuracao de cada jogo
Start-Process $exe -ArgumentList '--diagnostico',"$t\onde.txt" -Wait
$src=[ordered]@{}; foreach($x in Get-Content "$t\onde.txt"){ $c=$x -split ' \| '; if($c.Count -ge 3){ $src[$c[0]]=$c[2] } }
# usa os originais guardados na instalacao, quando existirem
foreach($k in @($src.Keys)){ $o="$app\originais\$k-$(Split-Path $src[$k] -Leaf)"; if(Test-Path -LiteralPath $o){ $src[$k]=$o } }
$f=@{}; foreach($k in $src.Keys){ $leaf=(Split-Path $src[$k] -Leaf) -replace ('^'+$k+'-'),''; $f[$k]="$j\$k-$leaf"; Copy-Item -LiteralPath $src[$k] $f[$k] }
function Get-Hashes { $h=@{}; foreach($k in $src.Keys){ $h[$k]=(Get-FileHash -LiteralPath $f[$k]).Hash }; $h }
function Invoke-Step($tela,$aberto){ $a=@('--teste',$t,$tela); if($aberto){$a+=$aberto}; $p=Start-Process $exe -ArgumentList $a -Wait -PassThru; if($p.ExitCode){throw 'app falhou'} }
function Test-That($nome,$ok){ "$(if($ok){'PASSOU'}else{'FALHOU'})  $nome" }
$TV='EPL0102';$LG='GSM5C8D'; $h0=Get-Hashes
if($Parte -ne 'resto'){
Invoke-Step $LG; $h1=Get-Hashes
"-- diferencas TV -> LG"
foreach($k in $src.Keys){ $o=@(Get-Content -LiteralPath $src[$k]); $n=@(Get-Content -LiteralPath $f[$k]); for($i=0;$i -lt $o.Count;$i++){ if($o[$i] -cne $n[$i]){ "$k $($i+1): $($o[$i].Trim()) => $($n[$i].Trim())" } } }
Invoke-Step $LG; $h=Get-Hashes; Test-That 'mesma tela nao muda nada' (-not ($src.Keys|?{$h[$_] -ne $h1[$_]}))
Invoke-Step $TV; $h=Get-Hashes; Test-That 'voltar para TV devolve arquivos identicos' (-not ($src.Keys|?{$h[$_] -ne $h0[$_]}))
# ajuste do usuario na TV deve ser lembrado
$l=$f.LeagueOfLegends; [IO.File]::WriteAllText($l,([IO.File]::ReadAllText($l) -replace 'EffectsQuality=4','EffectsQuality=1'))
Invoke-Step $LG; $a=[IO.File]::ReadAllText($l); Invoke-Step $TV; $b=[IO.File]::ReadAllText($l)
Test-That 'ajuste feito na TV fica so na TV' ($a -match 'EffectsQuality=4' -and $b -match 'EffectsQuality=1')
# jogo aberto: nao mexe; ao fechar, aplica
$x=(Get-FileHash -LiteralPath $f.NoMansSky).Hash; Invoke-Step $LG 'NoMansSky'; $y=(Get-FileHash -LiteralPath $f.NoMansSky).Hash
Invoke-Step $LG; $z=(Get-FileHash -LiteralPath $f.NoMansSky).Hash
Test-That 'jogo aberto nao e tocado' ($x -eq $y); Test-That 'ao fechar o jogo, aplica' ($z -eq $h1.NoMansSky)
$null=Get-Content -LiteralPath $f.Cyberpunk2077 -Raw|ConvertFrom-Json; [xml]$null2=Get-Content -LiteralPath $f.NoMansSky -Raw; Test-That 'JSON e XML validos' $true
# restaurar: LoL esta com ajuste mudado na TV; deve voltar ao original
Invoke-Step $TV; [IO.File]::AppendAllText($l,"`r`n; atalho novo do usuario")
$p=Start-Process $exe -ArgumentList '--restaurar',$t,$TV,'LeagueOfLegends' -Wait -PassThru; $r=[IO.File]::ReadAllText($l)
Test-That 'restaurar volta os graficos e preserva o resto' ($p.ExitCode -eq 0 -and $r -match 'EffectsQuality=4' -and $r -match 'Width=3840' -and $r -match 'atalho novo')
# anotacao estragada por queda de energia: refaz sozinho
$rl="$t\perfis\NoMansSky.estado"; [IO.File]::WriteAllBytes($rl,(New-Object byte[] 9)); Invoke-Step $TV
Test-That 'anotacao estragada se conserta' ([IO.File]::ReadAllText($rl) -eq "$TV|0" -and (Get-FileHash -LiteralPath $f.NoMansSky).Hash -eq $h0.NoMansSky)
# No Man's Sky regravado com aspas duplas (o jogo fez isso em 24/12/2026)
$nm=$f.NoMansSky; [IO.File]::WriteAllText($nm,([IO.File]::ReadAllText($nm) -replace "'",'"')); $q0=(Get-FileHash -LiteralPath $nm).Hash
Invoke-Step $LG; $ql=[IO.File]::ReadAllText($nm); Invoke-Step $TV
Test-That 'aspas duplas: ajusta e volta igual' ($ql -match 'name="ResolutionWidth" value="1920"' -and $ql -match 'name="MaxframeRate" value="100"' -and (Get-FileHash -LiteralPath $nm).Hash -eq $q0)
$pt="$t\perfis\NoMansSky.$TV.txt"; $ph=(Get-FileHash $pt).Hash; $guarda=[IO.File]::ReadAllBytes($nm); [IO.File]::WriteAllText($nm,'<outro formato/>'); Invoke-Step $LG
Test-That 'formato desconhecido: nao mexe nem perde o perfil' ([IO.File]::ReadAllText($nm) -eq '<outro formato/>' -and (Get-FileHash $pt).Hash -eq $ph)
[IO.File]::WriteAllBytes($nm,$guarda); Invoke-Step $TV
# baixar graficos sozinho: um ajuste por vez, so nos jogos com limite de FPS
$tv0=[IO.File]::ReadAllBytes($nm); $cy=$f.Cyberpunk2077; $c0=[IO.File]::ReadAllBytes($cy)
[IO.File]::WriteAllText($nm,([IO.File]::ReadAllText($nm) -replace '(name="MaxframeRate" value=)"[^"]*"','$1"60"'))
Start-Process $exe -ArgumentList '--aliviar',$t,$TV,'NoMansSky',"$t\al.txt" -Wait; $al=@(Get-Content "$t\al.txt" -Encoding utf8); $x1=[IO.File]::ReadAllText($nm); [xml]$null3=$x1
Test-That "No Man's Sky: $($al.Count) degraus, um por vez" ($al.Count -ge 5 -and $x1 -match 'VolumetricsQuality" value="TkGraphicsDetailTypes">\s*<Property name="GraphicDetail" value="Low"' -and $x1 -match 'name="ResolutionWidth" value="3840"')
Start-Process $exe -ArgumentList '--subir',$t,$TV,'NoMansSky',"$t\al.txt" -Wait; $n1=@(Get-Content "$t\al.txt").Count; Remove-Item "$t\busca.txt"; Start-Process $exe -ArgumentList '--subir',$t,$TV,'NoMansSky',"$t\al.txt" -Wait; $n2=@(Get-Content "$t\al.txt").Count; $x2=[IO.File]::ReadAllText($nm); [xml]$null4=$x2
Test-That "graficos com folga: nao repete o que falhou ($n1) e sobe o resto ($n2)" ($n1 -eq 0 -and $n2 -ge 5 -and $x2 -match 'ShadowQuality" value="TkGraphicsDetailTypes">\s*<Property name="GraphicDetail" value="High"')
Start-Process $exe -ArgumentList '--aliviar',$t,$LG,'NoMansSky',"$t\al.txt" -Wait; Test-That 'tela errada: nao baixa nada' (@(Get-Content "$t\al.txt").Count -eq 0)
[IO.File]::WriteAllText($cy,([IO.File]::ReadAllText($cy) -replace '("name": "MaximumFPS_OnOff",[^{}]*?"value": )\w+','$1false')); $s0=(Get-FileHash -LiteralPath $cy).Hash
Start-Process $exe -ArgumentList '--aliviar',$t,$TV,'Cyberpunk2077',"$t\al.txt" -Wait; Test-That 'sem limite de FPS: nao baixa nada' ((Get-FileHash -LiteralPath $cy).Hash -eq $s0)
[IO.File]::WriteAllText($cy,([IO.File]::ReadAllText($cy) -replace '("name": "MaximumFPS_OnOff",[^{}]*?"value": )\w+','$1true' -replace '("name": "MaximumFPS_Value",[^{}]*?"value": )\d+','${1}60'))
Start-Process $exe -ArgumentList '--aliviar',$t,$TV,'Cyberpunk2077',"$t\al.txt" -Wait; $j1=[IO.File]::ReadAllText($cy)|ConvertFrom-Json; $fora=@($j1.data.options | Where-Object { $_.name -in 'VolumetricCloudsQuality','CascadedShadowsResolution','MaxDynamicDecals','SubsurfaceScatteringQuality' -and -not ($_.value -eq 'Low' -and $_.index -eq 0) })
Test-That "Cyberpunk: $(@(Get-Content "$t\al.txt").Count) degraus, nome e numero batem" (@(Get-Content "$t\al.txt").Count -ge 4 -and $fora.Count -eq 0)
[IO.File]::WriteAllBytes($nm,$tv0); [IO.File]::WriteAllBytes($cy,$c0)
function Get-Caixa($linha){ [IO.File]::WriteAllText("$t\sessao.txt",$linha); Start-Process $exe -ArgumentList '--caixa',$t,'2026-12-24T10:00:00' -Wait; [IO.File]::ReadAllText("$t\caixa.txt") }
Test-That 'congelamento e percebido' ((Get-Caixa 'ABERTO|2026-12-24 09:40:00|Overwatch aberto') -match '09:40 - Overwatch')
Test-That 'desligamento normal nao gera alarme' ((Get-Caixa 'FIM|2026-12-24 09:40:00|') -eq 'nada')
Test-That 'so reabrir o app nao gera alarme' ((Get-Caixa 'ABERTO|2026-12-24 10:20:00|x') -eq 'nada')
Remove-Item "$t\quedas.txt"
} else { Invoke-Step $TV }
if($Parte -eq 'arquivos'){ "-- registro"; Get-Content "$t\registro.txt" | ?{$_ -match 'ERRO'}; "pasta de teste: $t"; return }
function Show-Parte($titulo,$arq){ "-- $titulo"; if(Test-Path "$t\$arq"){ Get-Content "$t\$arq" -Encoding utf8 } else { "FALHOU  $titulo nao respondeu" } }
# partes que nao dependem uma da outra rodam juntas
New-Item -ItemType Directory -Force "$t\parte2" | Out-Null; Get-ChildItem $t | Where-Object { $_.Name -ne 'parte2' } | Copy-Item -Destination "$t\parte2" -Recurse -Force
$ps=@(('--diagnostico',"$t\diag.txt"),('--auto',"$t\auto.txt"),('--saude',"$t\saude.txt","$t\saude.png"),('--som',"$t\som.txt"),('--ps',"$t\ps.txt"),('--geral',$t),('--placa',"$t\placa.txt"),('--console-teste',$t,$app,'1'),('--console-teste',"$t\parte2",$app,'2'),('--validar',"$t\val.txt"),('--imagem',$t,$LG,"$t\janela.png")) | ForEach-Object { Start-Process $exe -ArgumentList $_ -PassThru }
$ini=Get-Date; $fim=$ini.AddSeconds(240); while((Get-Date) -lt $fim -and (Get-Process -Id @($ps.Id) -ErrorAction SilentlyContinue)){ Start-Sleep -Milliseconds 300 }
foreach($p in $ps){ if(-not $p.HasExited){ "FALHOU  parte $($p.Id) nao terminou"; Stop-Process -Id $p.Id -ErrorAction SilentlyContinue } elseif(Get-Process -Id $p.Id -ErrorAction SilentlyContinue){ "AVISO  parte $($p.Id) terminou, mas demora a sair da memoria" } }; "partes: $([int]((Get-Date)-$ini).TotalSeconds) s"
Show-Parte 'diagnostico' 'diag.txt'; Show-Parte 'troca automatica (simulada)' 'auto.txt'; Show-Parte 'saude do PC (real)' 'saude.txt'; Show-Parte 'som' 'som.txt'; Show-Parte 'botao PS' 'ps.txt'; Show-Parte 'qualquer PC' 'geral.txt'; Show-Parte 'placa de video' 'placa.txt'; Show-Parte 'modo console' 'console.txt'; Show-Parte 'modo console, parte 2' 'parte2\console.txt'; Show-Parte 'troca de tela (so validacao)' 'val.txt'
Start-Process $exe -ArgumentList '--turbo',$t -Wait; Show-Parte 'turbo medido (sozinho, para nao atrapalhar os outros)' 'turbo_medido.txt'
Test-That 'imagens da janela' (-not ('janela','pagina1','pagina2','pagina3','pagina4','pagina5','boasvindas','espaco' | ?{ -not (Test-Path "$t\$_.png") }))
Add-Type -AssemblyName System.Drawing; $bm=New-Object Drawing.Bitmap "$t\pagina1.png"; $tons=@{}; for($x=270;$x -lt 370;$x++){ for($y=30;$y -lt 55;$y++){ $tons[$bm.GetPixel($x,$y).ToArgb()]=1 } }; $bm.Dispose(); Test-That "letras da janela lisas ($($tons.Count) tons)" ($tons.Count -gt 8)
Test-That 'nenhum arquivo temporario sobrou' (-not (Get-ChildItem $j -Filter *.telajogos))
# um "jogo" de verdade: copia do app dormindo dentro de uma pasta igual a da Steam (o app em uso ignora o nome JogoTeste)
$fj="$t\steamapps\common\JogoTeste"; New-Item -ItemType Directory $fj | Out-Null; Copy-Item $exe "$fj\jogoteste.exe"
$fake=Start-Process "$fj\jogoteste.exe" -ArgumentList '--dormir' -PassThru
Start-Process $exe -ArgumentList '--outros',"$t\outros.txt" -Wait; Show-Parte 'outros jogos' 'outros.txt'
if(-not $fake.HasExited){ Stop-Process -Id $fake.Id }
"-- registro"; Get-Content "$t\registro.txt" | ?{$_ -match 'reconhecidos|ERRO'}
"pasta de teste: $t"
