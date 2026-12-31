# Kurulum sürerken (kilitli) ekranın görüntüsünü iki temada alır; kilitli program adları okunur olmalı
param([string]$Exe)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()
$a = [Reflection.Assembly]::LoadFrom((Resolve-Path $Exe).Path)
$bf = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
$tForm = $a.GetType('AnaForm'); $tTema = $a.GetType('Tema')
$hata = $false
foreach ($ad in 'KoyuT', 'Acik') {
  $tema = $tTema.GetField($ad, $bf).GetValue($null)
  $f = [Activator]::CreateInstance($tForm)
  $tForm.GetMethod('TemaUygula', $bf).Invoke($f, @($tema, $false)) | Out-Null
  $f.TopMost = $true; $f.Show()
  $tForm.GetMethod('Kilitle', $bf).Invoke($f, @($true)) | Out-Null
  $b1 = $tForm.GetField('b1', $bf).GetValue($f)
  $soluk = $tTema.GetField('Soluk', $bf).GetValue($tema); $kart = $tTema.GetField('Kart', $bf).GetValue($tema)
  1..12 | ForEach-Object { $b1.Satir('x', "Microsoft Corporation AudioProcessingObject Driver Update deneme satiri uzun $_", $soluk) | Out-Null }
  for ($i = 0; $i -lt 20; $i++) { [Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 50 }
  $bmp = New-Object Drawing.Bitmap $f.Width, $f.Height
  $g = [Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen($f.Location, [Drawing.Point]::Empty, $f.Size); $bmp.Save("$PWD\gorunum-$ad.png")
  # Kilitli bir kutunun yazısındaki en belirgin renk, karttan yeterince ayrılmalı
  $k = $tForm.GetField('programlar', $bf).GetValue($f)[0].Kutu
  $kb = New-Object Drawing.Bitmap $k.Width, $k.Height; $k.DrawToBitmap($kb, $k.ClientRectangle)
  $fark = 0
  for ($x = 22; $x -lt $kb.Width; $x++) { for ($y = 0; $y -lt $kb.Height; $y++) { $d = [Math]::Abs($kb.GetPixel($x, $y).G - $kart.G); if ($d -gt $fark) { $fark = $d } } }
  "$ad : kilitli = $(-not $k.Enabled), yazı/zemin farkı = $fark"
  if ($k.Enabled -or $fark -lt 80) { $hata = $true }
  $f.Dispose()
}
if ($hata) { Write-Error 'Kilitli program adları okunmuyor'; exit 1 }
exit 0
