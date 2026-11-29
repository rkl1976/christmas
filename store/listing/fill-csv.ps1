# Builds the folder Partner Center imports a whole Store listing from (Store listings, Import listings): the CSV
# filled from store\listing\*.md, the screenshots of each language with their captions, and the Store logos.
#
#   powershell -ExecutionPolicy Bypass -File store\listing\fill-csv.ps1 [-Shots <folder>] [-Out <folder>]
#
# -Template: the CSV Partner Center's Store listings page exports (Field, ID and Type stay as exported). The one
#   beside this script is the export of 2026-11-21; export a new one if the listing has got fields or languages
#   since, or if something typed in by hand in Partner Center is to survive: an import replaces the whole listing.
# -Shots: a folder with one sub-folder per language (da-dk, en-us, ...) holding the screenshots, shown in the
#   order of their names, and a captions.txt (file name, a tab, the caption) as store\screenshots\export.ps1 writes.
# The images are copied flat into the output folder, and the CSV names them as "<folder>/<file>".
# Run with Windows PowerShell 5.1.
param([string]$Template = '', [string]$Shots = '', [string]$Out = '')
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo = Split-Path -Parent (Split-Path -Parent $here)
$downloads = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'Downloads'
if (-not $Template) { $Template = Join-Path $here 'listing-template.csv' }
if (-not $Shots) { $Shots = Join-Path $downloads 'DesktopHygge-screenshots' }
if (-not $Out) { $Out = Join-Path $downloads 'DesktopHygge-listing' }
$root = Split-Path $Out -Leaf
if (Test-Path $Out) { Remove-Item -LiteralPath $Out -Recurse -Force }
New-Item -ItemType Directory $Out | Out-Null

# Store logos: the app's icon (tools\AppIcon.ps1)
. (Join-Path $repo 'tools\AppIcon.ps1')
foreach ($size in 300, 1080) {
  $bmp = Get-AppIconBitmap $size
  $bmp.Save((Join-Path $Out "logo-$size.png"), [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}

# the texts: the sections of each store\listing\<lang>.md
function Read-Listing([string]$lang) {
  $sec = @{}; $cur = $null
  foreach ($line in [IO.File]::ReadAllLines((Join-Path $here "$lang.md"), [Text.Encoding]::UTF8)) {
    if ($line -match '^## (.+)$') { $cur = $Matches[1]; $sec[$cur] = New-Object System.Collections.Generic.List[string]; continue }
    if ($cur) { $sec[$cur].Add($line) }
  }
  $r = @{}
  $r.Short = (($sec['Short description'] | Where-Object { $_.Trim() }) -join ' ').Trim()
  $r.Description = (($sec['Description'] -join "`n").Trim()) -replace "`n{3,}", "`n`n"
  $r.Features = @($sec['Product features'] | Where-Object { $_ -match '^- ' } | ForEach-Object { $_.Substring(2).Trim() })
  $r.Terms = @((($sec['Search terms'] | Where-Object { $_.Trim() }) -join ',').Split(',') | ForEach-Object { $_.Trim() } | Where-Object { $_ })
  $r.News = (($sec["What's new"] | Where-Object { $_.Trim() }) -join ' ').Trim()
  $r.Requires = (($sec['Additional system requirements'] | Where-Object { $_.Trim() }) -join ' ').Trim()
  return $r
}

# (every row is kept, also the empty ones the export has between its groups of fields)
$rows = @(Import-Csv -Path $Template -Encoding UTF8)
$langs = @($rows[0].PSObject.Properties.Name | Where-Object { $_ -match '^[a-z]{2}-[a-z]{2}$' })
foreach ($lang in $langs) {
  $t = Read-Listing $lang
  if ($t.Features.Count -gt 20 -or $t.Terms.Count -gt 7) { throw "$lang has too many features or search terms" }
  if ($t.Description.Length -gt 10000 -or $t.News.Length -gt 1500 -or $t.Short.Length -gt 1000) { throw "$lang has a text that is too long" }
  foreach ($x in $t.Features) { if ($x.Length -gt 200) { throw "$lang has a feature over 200 characters: $x" } }

  # this language's screenshots and captions
  $pics = @(); $captions = @{}
  $dir = Join-Path $Shots $lang
  if (Test-Path $dir) {
    $pics = @(Get-ChildItem $dir -Filter *.png | Sort-Object Name)
    $capFile = Join-Path $dir 'captions.txt'
    if (Test-Path $capFile) { foreach ($line in [IO.File]::ReadAllLines($capFile, [Text.Encoding]::UTF8)) { $k, $v = $line.Split("`t", 2); if ($v) { $captions[$k] = $v } } }
    foreach ($s in $pics) { Copy-Item $s.FullName (Join-Path $Out "$lang-$($s.Name)") }
  }
  if ($pics.Count -gt 10) { throw "$lang has more than 10 screenshots" }

  foreach ($row in $rows) {
    $f = $row.Field
    $v = $null
    if ($f -eq 'Description') { $v = $t.Description }
    elseif ($f -eq 'ShortDescription') { $v = $t.Short }
    elseif ($f -eq 'ReleaseNotes') { $v = $t.News }
    elseif ($f -eq 'MinimumHardwareReq1') { $v = $t.Requires }
    elseif ($f -match '^Feature(\d+)$') { $i = [int]$Matches[1] - 1; if ($i -lt $t.Features.Count) { $v = $t.Features[$i] } }
    elseif ($f -match '^SearchTerm(\d+)$') { $i = [int]$Matches[1] - 1; if ($i -lt $t.Terms.Count) { $v = $t.Terms[$i] } }
    elseif ($f -match '^DesktopScreenshot(\d+)$') { $i = [int]$Matches[1] - 1; if ($i -lt $pics.Count) { $v = "$root/$lang-$($pics[$i].Name)" } }
    elseif ($f -match '^DesktopScreenshotCaption(\d+)$') { $i = [int]$Matches[1] - 1; if ($i -lt $pics.Count -and $captions[$pics[$i].Name]) { $v = $captions[$pics[$i].Name] } }
    elseif ($f -eq 'StoreLogo300x300') { $v = "$root/logo-300.png" }
    elseif ($f -eq 'StoreLogo1080x1080') { $v = "$root/logo-1080.png" }
    if ($v -ne $null) { $row.$lang = $v }
  }
  "{0}: description {1} chars, what's new {2} chars, {3} features, {4} search terms, {5} screenshots, {6} captions" -f $lang, $t.Description.Length, $t.News.Length, $t.Features.Count, $t.Terms.Count, $pics.Count, $captions.Count
}

# written as it was exported: UTF-8 with BOM, every field quoted, CRLF between the rows
$csvFile = Join-Path $Out 'listingData.csv'
$cols = $rows[0].PSObject.Properties.Name
$sb = New-Object System.Text.StringBuilder
[void]$sb.Append((($cols | ForEach-Object { '"' + $_.Replace('"', '""') + '"' }) -join ',') + "`r`n")
foreach ($row in $rows) {
  [void]$sb.Append((($cols | ForEach-Object { $x = [string]$row.$_; '"' + $x.Replace("`r`n", "`n").Replace('"', '""') + '"' }) -join ',') + "`r`n")
}
[IO.File]::WriteAllText($csvFile, $sb.ToString(), (New-Object System.Text.UTF8Encoding $true))
"written: $csvFile ($($rows.Count) rows)"
"{0} files, {1:N0} MB in {2}" -f @(Get-ChildItem $Out).Count, ((Get-ChildItem $Out | Measure-Object Length -Sum).Sum / 1MB), $Out
