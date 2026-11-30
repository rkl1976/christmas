# Copies the chosen screenshots to the folder the Store listing is filled from (store\listing\fill-csv.ps1), one
# sub-folder per language, numbered in the order they are to be shown, and writes each language's captions.
#
# -Picks: "lang-key-tenths" for every picture chosen, e.g. "da-0-050,da-sneboldkamp-170". The key is a theme's
#   number (a picture shoot.ps1 took of a theme, "<lang>-<n>-<name>-<tenths>.png") or a scene's name (a picture of
#   a scene, "<lang>-<scene>-<tenths>.png"). Pictures already in the folder keep their place in the order and are
#   only given their new number.
param([string]$From, [string]$To, [string]$Picks = '')
$themes = 'jul', 'efteraar', 'muertos', 'halloween', 'nytaar', 'karneval'
# the order in the listing: the two on the first listing's Christmas picture, then the six themes
$order = 'julemand', 'sneboldkamp', 'jul', 'efteraar', 'muertos', 'halloween', 'nytaar', 'karneval'
$langDirs = @{ da = 'da-dk'; en = 'en-us'; sv = 'sv-se'; de = 'de-de'; nl = 'nl-nl' }
$captions = @{
  da = @{ julemand = 'Julemanden flyver forbi, mens sneen lægger sig på dine vinduer'
          sneboldkamp = 'Snemanden er færdig: tid til sneboldkamp'
          jul = 'Jul: sne på vinduerne, julemanden på himlen og seks temaer at vælge imellem'
          efteraar = 'Efterår: blade, trækgæs, drage og fugleskræmsel. Du bestemmer selv, hvor meget der falder'
          muertos = 'De dødes dag: tagetesblade, sommerfugle og calacas. Vælg selv, hvem der kommer forbi'
          halloween = 'Halloween: heks, græskarlygter og spøgelser. Genvejstaster virker fra alle programmer'
          nytaar = 'Nytår: konfetti, raketter og nedtælling. Strømsparetilstand til den bærbare'
          karneval = 'Karneval: et optog i bunden af skærmen, og indstillingsvinduet følger temaets farver' }
  en = @{ julemand = 'Santa flies by while the snow settles on your windows'
          sneboldkamp = 'The snowman is finished: time for a snowball fight'
          jul = 'Christmas: snow on your windows, Santa in the sky, and six themes to choose from'
          efteraar = 'Autumn: leaves, geese, a kite and a scarecrow. You decide how much falls'
          muertos = 'Day of the Dead: marigold petals, butterflies and calacas. Choose who comes by'
          halloween = 'Halloween: a witch, jack-o''-lanterns and ghosts. Hotkeys work from any app'
          nytaar = 'New Year: confetti, rockets and a countdown. A power-save mode for your laptop'
          karneval = 'Carnival: a parade along the bottom of the screen, and the settings follow the theme''s colours' }
  sv = @{ julemand = 'Tomten flyger förbi medan snön lägger sig på dina fönster'
          sneboldkamp = 'Snögubben är klar: dags för snöbollskrig'
          jul = 'Jul: snö på dina fönster, tomten på himlen och sex teman att välja mellan'
          efteraar = 'Höst: löv, flyttgäss, drake och fågelskrämma. Du bestämmer hur mycket som faller'
          muertos = 'De dödas dag: tagetesblad, fjärilar och calacas. Välj själv vilka som kommer förbi'
          halloween = 'Halloween: häxa, pumpalyktor och spöken. Kortkommandon fungerar från alla program'
          nytaar = 'Nyår: konfetti, raketer och nedräkning. Strömsparläge för din bärbara dator'
          karneval = 'Karneval: ett tåg längs skärmens nederkant, och inställningarna följer temats färger' }
  de = @{ julemand = 'Der Weihnachtsmann fliegt vorbei, während der Schnee auf deinen Fenstern liegen bleibt'
          sneboldkamp = 'Der Schneemann ist fertig: Zeit für eine Schneeballschlacht'
          jul = 'Weihnachten: Schnee auf deinen Fenstern, der Weihnachtsmann am Himmel und sechs Themen zur Auswahl'
          efteraar = 'Herbst: Blätter, Wildgänse, Drachen und Vogelscheuche. Du bestimmst, wie viel fällt'
          muertos = 'Tag der Toten: Tagetesblüten, Schmetterlinge und Calacas. Wähle, wer vorbeikommt'
          halloween = 'Halloween: Hexe, Kürbislaternen und Gespenster. Tastenkürzel funktionieren aus jedem Programm'
          nytaar = 'Silvester: Konfetti, Raketen und Countdown. Stromsparmodus für deinen Laptop'
          karneval = 'Karneval: ein Umzug am unteren Bildschirmrand, und die Einstellungen folgen den Farben des Themas' }
  nl = @{ julemand = 'De Kerstman vliegt voorbij terwijl de sneeuw op je vensters blijft liggen'
          sneboldkamp = 'De sneeuwpop is klaar: tijd voor een sneeuwballengevecht'
          jul = 'Kerst: sneeuw op je vensters, de Kerstman in de lucht en zes thema''s om uit te kiezen'
          efteraar = 'Herfst: bladeren, ganzen, een vlieger en een vogelverschrikker. Jij bepaalt hoeveel er valt'
          muertos = 'Dag van de Doden: afrikaantjes, vlinders en calacas. Kies zelf wie er langskomt'
          halloween = 'Halloween: een heks, pompoenlantaarns en spoken. Sneltoetsen werken vanuit elk programma'
          nytaar = 'Oud en nieuw: confetti, vuurpijlen en aftellen. Een energiebesparende modus voor je laptop'
          karneval = 'Carnaval: een optocht langs de onderkant van het scherm, en de instellingen volgen de kleuren van het thema' }
}
$utf8 = New-Object System.Text.UTF8Encoding $false

# the new pictures, each under its name in a holding place
foreach ($pick in @($Picks.Split(',') | Where-Object { $_.Trim() })) {
  $lang, $key, $tenths = $pick.Trim().Split('-')
  if ($key -match '^\d+$') { $name = $themes[[int]$key]; $src = Join-Path $From ("{0}-{1}-{2}-{3}.png" -f $lang, $key, $name, $tenths) }
  else { $name = $key; $src = Join-Path $From ("{0}-{1}-{2}.png" -f $lang, $key, $tenths) }
  if (-not (Test-Path $src)) { "missing: $src"; continue }
  $dir = Join-Path $To $langDirs[$lang]
  New-Item -ItemType Directory -Force $dir | Out-Null
  Get-ChildItem $dir -Filter "*-$name.png" | Remove-Item -Force
  Copy-Item $src (Join-Path $dir "new-$name.png") -Force
}

# every language's pictures numbered in the listing's order, and their captions
foreach ($lang in $langDirs.Keys) {
  $dir = Join-Path $To $langDirs[$lang]
  if (-not (Test-Path $dir)) { continue }
  $n = 0; $lines = @()
  foreach ($name in $order) {
    $have = @(Get-ChildItem $dir -Filter "*-$name.png")
    if ($have.Count -eq 0) { continue }
    $n++
    $final = "{0:00}-{1}.png" -f $n, $name
    if ($have[0].Name -ne $final) { Rename-Item $have[0].FullName ("tmp-" + $final) }
    $lines += "$final`t$($captions[$lang][$name])"
  }
  Get-ChildItem $dir -Filter 'tmp-*.png' | ForEach-Object { Rename-Item $_.FullName $_.Name.Substring(4) }
  [IO.File]::WriteAllLines((Join-Path $dir 'captions.txt'), $lines, $utf8)
  "{0}: {1}" -f $langDirs[$lang], ((Get-ChildItem $dir -Filter *.png | Sort-Object Name | ForEach-Object { $_.Name }) -join ', ')
}
