param([string]$Saida='TelaJogos_novo.exe')
$app=$PSScriptRoot; $w="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
# icone do programa: as quatro barras da marca, desenhadas em cada tamanho
Add-Type -AssemblyName System.Drawing; $pngs=@(); $tams=16,20,24,32,40,48,64,256
foreach($n in $tams){ $b=New-Object Drawing.Bitmap $n,$n; $g=[Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'; $p=New-Object Drawing.Drawing2D.GraphicsPath; $d=[Math]::Max(4,[int]($n*0.44)); $m=$n-1
  $p.AddArc(0,0,$d,$d,180,90); $p.AddArc($m-$d,0,$d,$d,270,90); $p.AddArc($m-$d,$m-$d,$d,$d,0,90); $p.AddArc(0,$m-$d,$d,$d,90,90); $p.CloseFigure(); $f=New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(16,16,19)); $g.FillPath($f,$p); $l=New-Object Drawing.Pen ([Drawing.Color]::FromArgb(70,70,76)); $g.DrawPath($l,$p); $g.SmoothingMode='None'
  $larg=[Math]::Max(2,[Math]::Round($n*0.11)); $vao=[Math]::Max(1,[Math]::Round($n*0.055)); $x=[Math]::Floor(($n-4*$larg-3*$vao)/2); $base=[Math]::Round($n*0.77); foreach($h in 0.27,0.42,0.55,0.35){ $a=[Math]::Round($n*$h); $g.FillRectangle([Drawing.Brushes]::White,[int]$x,[int]($base-$a),[int]$larg,[int]$a); $x+=$larg+$vao }
  $s=New-Object IO.MemoryStream; $b.Save($s,[Drawing.Imaging.ImageFormat]::Png); $pngs+=,$s.ToArray(); $g.Dispose(); $b.Dispose() }
$s=New-Object IO.MemoryStream; $o=New-Object IO.BinaryWriter $s; $o.Write([uint16]0); $o.Write([uint16]1); $o.Write([uint16]$tams.Count); $pos=6+16*$tams.Count
for($i=0;$i -lt $tams.Count;$i++){ $n=$tams[$i]%256; $o.Write([byte]$n); $o.Write([byte]$n); $o.Write([uint16]0); $o.Write([uint16]1); $o.Write([uint16]32); $o.Write([uint32]$pngs[$i].Length); $o.Write([uint32]$pos); $pos+=$pngs[$i].Length }
foreach($q in $pngs){ $o.Write([byte[]]$q) }; [IO.File]::WriteAllBytes("$app\icone.ico",$s.ToArray())
$md="$env:WINDIR\System32\WinMetadata"
& "$w\csc.exe" /nologo /target:winexe /optimize+ /win32icon:"$app\icone.ico" /resource:"$app\icone.ico",icone.ico /resource:"$app\codigo\idiomas.tsv",idiomas.tsv /resource:"$app\codigo\gerador\gerador.dll",gerador.dll /out:"$app\$Saida" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:"$w\WPF\PresentationFramework.dll" /r:"$w\WPF\PresentationCore.dll" /r:"$w\WPF\WindowsBase.dll" /r:"$w\System.Xaml.dll" /r:"$w\WPF\UIAutomationClient.dll" /r:"$w\WPF\UIAutomationTypes.dll" /r:"$w\System.Runtime.dll" /r:"$w\System.Runtime.InteropServices.WindowsRuntime.dll" /r:"$md\Windows.Foundation.winmd" /r:"$md\Windows.Media.winmd" /r:"$md\Windows.Storage.winmd" (Get-ChildItem "$app\codigo" -Filter *.cs | ForEach-Object FullName)
if($LASTEXITCODE){ throw 'falha ao compilar' }
