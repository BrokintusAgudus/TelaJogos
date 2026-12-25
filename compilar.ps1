param([string]$Saida='TelaJogos_novo.exe')
$app=$PSScriptRoot; $w="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
& "$w\csc.exe" /nologo /target:winexe /optimize+ /out:"$app\$Saida" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Web.Extensions.dll /r:"$w\WPF\PresentationFramework.dll" /r:"$w\WPF\PresentationCore.dll" /r:"$w\WPF\WindowsBase.dll" /r:"$w\System.Xaml.dll" (Get-ChildItem $app -Filter *.cs | ForEach-Object FullName)
if($LASTEXITCODE){ throw 'falha ao compilar' }
