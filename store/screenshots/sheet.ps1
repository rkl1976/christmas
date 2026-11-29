# Lays the pictures that match -Filter out side by side in one small picture (a contact sheet), to choose from.
param([string]$Dir, [string]$Filter = '*.png', [string]$Out, [int]$Columns = 4, [int]$CellWidth = 640, [string]$Crop = '')
Add-Type -AssemblyName System.Drawing
$files = @(Get-ChildItem $Dir -Filter $Filter | Sort-Object Name)
if ($files.Count -eq 0) { 'no pictures'; exit 1 }
$first = [System.Drawing.Image]::FromFile($files[0].FullName)
$src = New-Object System.Drawing.Rectangle 0, 0, $first.Width, $first.Height
if ($Crop) { $c = $Crop.Split(',') | ForEach-Object { [int]$_ }; $src = New-Object System.Drawing.Rectangle $c[0], $c[1], $c[2], $c[3] }
$first.Dispose()
$cellH = [int]($CellWidth * $src.Height / $src.Width)
$rows = [Math]::Ceiling($files.Count / $Columns)
$sheet = New-Object System.Drawing.Bitmap ($Columns * $CellWidth), ($rows * $cellH)
$g = [System.Drawing.Graphics]::FromImage($sheet); $g.InterpolationMode = 'HighQualityBicubic'
$font = New-Object System.Drawing.Font 'Segoe UI', 13
for ($i = 0; $i -lt $files.Count; $i++) {
  $img = [System.Drawing.Image]::FromFile($files[$i].FullName)
  $x = ($i % $Columns) * $CellWidth; $y = [Math]::Floor($i / $Columns) * $cellH
  $g.DrawImage($img, (New-Object System.Drawing.Rectangle $x, $y, $CellWidth, $cellH), $src, [System.Drawing.GraphicsUnit]::Pixel)
  $img.Dispose()
  $g.FillRectangle([System.Drawing.Brushes]::Black, $x, $y, 250, 24)
  $g.DrawString($files[$i].BaseName, $font, [System.Drawing.Brushes]::Yellow, $x + 2, $y)
}
$g.Dispose()
$sheet.Save($Out, [System.Drawing.Imaging.ImageFormat]::Jpeg); $sheet.Dispose()
"$Out  ($($files.Count) pictures)"
