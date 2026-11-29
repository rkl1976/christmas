# Takes the Store screenshots on the primary screen of the real desktop, and puts the desktop back afterwards.
# For each language and theme: the theme's wallpaper on that screen alone, the app started on a test settings file
# with the settings window open (placed without taking the focus), and the screen's picture at the given seconds.
# With -Terminal a real Windows Terminal window stands beside it for the whole run, showing the app's live
# dashboard (tools\nordpol.ps1); the app is first run for -Warm seconds so the dashboard has something to show.
# Before: the slideshow's set-up is saved, the desktop icons are hidden and other programs' windows on that screen
# are parked outside the screens. After (also if something fails): all of it is put back. `-Restore` only puts
# back, from the state file, for when a run was cut short. Run with Windows PowerShell 5.1.
param([string[]]$Langs = @('da'), [string]$Themes = "0,1,2,3,4,5", [string]$Out, [string[]]$At = @('7,10,13,16,20,24'),
      [string]$Wallpapers, [string]$Exe = '', [switch]$Terminal, [int]$Warm = 45, [switch]$Restore)
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Path (Join-Path $here 'Desk.cs') -ReferencedAssemblies System.Drawing
[void][Desk]::SetProcessDpiAwarenessContext([IntPtr](-4))
$repo = Split-Path -Parent (Split-Path -Parent $here)
if (-not $Exe) { $Exe = Join-Path $repo 'JuleHygge.exe' }
# (the state and the test settings are kept outside the repo: the state names the owner's wallpaper folder)
$work = Join-Path $env:TEMP 'julehygge-shots'; New-Item -ItemType Directory -Force $work | Out-Null
$stateFile = Join-Path $work 'state.json'
$At = @($At | ForEach-Object { $_.Split(';') }); $Langs = @($Langs | ForEach-Object { $_.Split(',') }); $ThemeList = @($Themes.Split(",") | ForEach-Object { [int]$_ })

function Put-Back($state) {
  Get-Process JuleHygge -ErrorAction SilentlyContinue | Stop-Process -Force
  foreach ($m in $state.moved) { [Desk]::MoveTo([long]$m.h, [int]$m.x, [int]$m.y) }
  if ($state.icons) { [void][Desk]::ShowIcons($true) }
  if ($state.folder) { [Desk]::RestoreSlideshow($state.folder, [int]$state.options, [uint32]$state.tick) }
  'desktop put back'
}

if ($Restore) {
  if (-not (Test-Path $stateFile)) { 'no state file'; exit 1 }
  Put-Back (Get-Content $stateFile -Raw | ConvertFrom-Json)
  exit 0
}

$names = 'jul', 'efteraar', 'muertos', 'halloween', 'nytaar', 'karneval'
$pages = 0, 1, 2, 5, 4, 0                      # the settings page shown with each theme
$places = @(@(70, 40), @(70, 60), @(70, 60), @(70, 80), @(70, 40), @(70, 60))   # where the window stands
$locales = @{ da = 'da_DK'; en = 'en_US'; sv = 'sv_SE'; de = 'de_DE'; nl = 'nl_NL' }
$scr = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$mon = [Desk]::MonitorAt($scr.X, $scr.Y)
New-Item -ItemType Directory -Force $Out | Out-Null
$ini = Join-Path $work 'settings.ini'

# The app on the test settings, with the theme and the language given (and the test aids the pictures need).
function Start-App([int]$t, [string]$lang, [string[]]$appArgs) {
  $set = [ordered]@{ Snow = 1; SnowGround = 1; Santa = 1; Nisser = 1; Lights = 1; PauseFullscreen = 0; Snowman = 1; AllScreens = 0; Plow = 0; WindowSnow = 1
    Sound = 0; PlowSound = 0; SoundLevel = 1; SnowLevel = 1; NisseCount = 5; PowerSave = 0; FrameRate = 30; Theme = $t; Kite = 1; Folk = 0; Carnival = 0
    AutoUpdate = 0; Language = ''; FirstRun = '2026-11-01'; CalendarYear = 2026; SnowmanSeenStage = 12; OfrendaSeconds = 39600; LastDoorNotice = (Get-Date -Format 'yyyy-MM-dd') }
  [IO.File]::WriteAllLines($ini, @($set.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }))
  $env:JULE_SETTINGS = $ini; $env:JULE_NO_SUPERVISOR = '1'; $env:JULE_OFFSCREEN = '1'; $env:JULE_STORE = '1'; $env:JULE_DEEPSNOW = '1'; $env:JULE_DEBUG = '1'
  $env:JULE_LOCALE = $locales[$lang]
  if ($t -eq 0) { $env:JULE_GIFTS = '2' } else { Remove-Item Env:JULE_GIFTS -ErrorAction SilentlyContinue }
  Start-Process $Exe -ArgumentList $appArgs -PassThru
}
function Stop-App($p) {
  Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
  for ($i = 0; $i -lt 40 -and (Get-Process JuleHygge -ErrorAction SilentlyContinue); $i++) { Start-Sleep -Milliseconds 100 }
}

# what is there now, saved before anything is touched
$folders = [Desk]::SlideshowFolders()
$opt = [Desk]::SlideshowOptions().Split(',')
$state = [ordered]@{ folder = $(if ($folders.Count -eq 1) { $folders[0] } else { '' }); options = $opt[0]; tick = $opt[1]; icons = [Desk]::IconsShown(); moved = @() }
if ($folders.Count -ne 1) { "the wallpaper is not a slideshow of one folder ($($folders.Count)): not touching it"; exit 1 }
$state | ConvertTo-Json | Set-Content $stateFile -Encoding UTF8

$term = [IntPtr]::Zero
try {
  if ($state.icons) { [void][Desk]::ShowIcons($false) }
  $moved = [Desk]::MoveAway($scr.Left, $scr.Top, $scr.Right, $scr.Bottom, -20000, [uint32[]]@())
  $state.moved = @($moved | ForEach-Object { @{ h = $_.Handle.ToInt64(); x = $_.X; y = $_.Y; program = $_.Program } })
  $state | ConvertTo-Json -Depth 4 | Set-Content $stateFile -Encoding UTF8
  "parked: " + (($moved | ForEach-Object { $_.Program }) -join ', ')

  if ($Terminal) {
    $before = [Desk]::WindowsOfClass('CASCADIA_HOSTING_WINDOW_CLASS')
    $front = [Desk]::GetForegroundWindow()
    Start-Process wt.exe -ArgumentList '--pos', "$($scr.X + 1600),$($scr.Y + 70)", '--size', '96,27', '-w', 'new', 'new-tab', '--title', '"Nordpol kontrolcenter"', '--suppressApplicationTitle',
      'powershell.exe', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', ('"' + (Join-Path $repo 'tools\nordpol.ps1') + '"')
    for ($i = 0; $i -lt 80 -and $term -eq [IntPtr]::Zero; $i++) {
      Start-Sleep -Milliseconds 100
      foreach ($h in [Desk]::WindowsOfClass('CASCADIA_HOSTING_WINDOW_CLASS')) { if (-not $before.Contains($h)) { $term = $h } }
    }
    Start-Sleep -Milliseconds 1500
    if ($term -ne [IntPtr]::Zero) { $r = [Desk]::RectOf($term); [Desk]::Place($term, $scr.Right - 70 - $r[2], $scr.Y + 70); "terminal $($r[2])x$($r[3])" } else { 'no terminal window' }
    if ($front -ne [IntPtr]::Zero) { [void][Desk]::SetForegroundWindow($front) }
    # the app runs for a while first, so the dashboard has a curve and some events to show
    [Desk]::SetWallpaper($mon, (Join-Path $Wallpapers "baggrund-$($names[$ThemeList[0]]).jpg"))
    $p = Start-App 0 $Langs[0] @('--julemand')
    Start-Sleep -Seconds $Warm
    Stop-App $p
  }

  $n = 0
  foreach ($lang in $Langs) {
    foreach ($t in $ThemeList) {
      $times = if ($At.Count -gt 1) { $At[$t] } else { $At[0] }
      $times = @($times.Split(',') | ForEach-Object { [double]$_ })
      [Desk]::SetWallpaper($mon, (Join-Path $Wallpapers "baggrund-$($names[$t]).jpg"))
      Start-Sleep -Milliseconds $(if ($n -eq 0) { 4000 } else { 2800 })
      $n++
      $p = Start-App $t $lang @("--indstillinger=$($pages[$t])", '--julemand')
      $start = [DateTime]::Now
      $win = [IntPtr]::Zero
      for ($i = 0; $i -lt 60 -and $win -eq [IntPtr]::Zero; $i++) { Start-Sleep -Milliseconds 100; $win = [Desk]::FindByProcess([uint32]$p.Id, 'Hygge: ') }
      if ($win -ne [IntPtr]::Zero) { Start-Sleep -Milliseconds 600; [Desk]::Place($win, $scr.X + $places[$t][0], $scr.Y + $places[$t][1]) } else { "  $lang ${t}: no settings window" }
      foreach ($sec in $times) {
        $wait = $sec - ([DateTime]::Now - $start).TotalSeconds
        if ($wait -gt 0) { Start-Sleep -Milliseconds ([int]($wait * 1000)) }
        [Desk]::Capture($scr.X, $scr.Y, $scr.Width, $scr.Height, (Join-Path $Out ("{0}-{1}-{2}-{3:000}.png" -f $lang, $t, $names[$t], [int]($sec * 10))))
      }
      Stop-App $p
      "  $lang $($names[$t]) done"
    }
  }
}
finally {
  Remove-Item Env:JULE_SETTINGS, Env:JULE_NO_SUPERVISOR, Env:JULE_OFFSCREEN, Env:JULE_STORE, Env:JULE_DEEPSNOW, Env:JULE_DEBUG, Env:JULE_LOCALE, Env:JULE_GIFTS -ErrorAction SilentlyContinue
  if ($term -ne [IntPtr]::Zero) { [Desk]::Close($term) }
  Put-Back $state
}
