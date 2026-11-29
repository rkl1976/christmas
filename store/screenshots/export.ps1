# Copies the chosen screenshots to the folder the Store listing is filled from, one sub-folder per language, named
# in the order they are to be shown, and writes each language's captions beside them.
# -Picks: "lang-theme-tenths" for every picture chosen, e.g. "da-0-050,da-1-062".
param([string]$From, [string]$To, [string]$Picks)
$names = 'jul', 'efteraar', 'muertos', 'halloween', 'nytaar', 'karneval'
$langDirs = @{ da = 'da-dk'; en = 'en-us'; sv = 'sv-se'; de = 'de-de'; nl = 'nl-nl' }
$captions = @{
  da = @('Jul: sne på vinduerne, julemanden på himlen og seks temaer at vælge imellem',
         'Efterår: blade, trækgæs, drage og fugleskræmsel. Du bestemmer selv, hvor meget der falder',
         'De dødes dag: tagetesblade, sommerfugle og calacas. Vælg selv, hvem der kommer forbi',
         'Halloween: heks, græskarlygter og spøgelser. Genvejstaster virker fra alle programmer',
         'Nytår: konfetti, raketter og nedtælling. Strømsparetilstand til den bærbare',
         'Karneval: et optog i bunden af skærmen, og indstillingsvinduet følger temaets farver')
  en = @('Christmas: snow on your windows, Santa in the sky, and six themes to choose from',
         'Autumn: leaves, geese, a kite and a scarecrow. You decide how much falls',
         'Day of the Dead: marigold petals, butterflies and calacas. Choose who comes by',
         'Halloween: a witch, jack-o''-lanterns and ghosts. Hotkeys work from any app',
         'New Year: confetti, rockets and a countdown. A power-save mode for your laptop',
         'Carnival: a parade along the bottom of the screen, and the settings follow the theme''s colours')
  sv = @('Jul: snö på dina fönster, tomten på himlen och sex teman att välja mellan',
         'Höst: löv, flyttgäss, drake och fågelskrämma. Du bestämmer hur mycket som faller',
         'De dödas dag: tagetesblad, fjärilar och calacas. Välj själv vilka som kommer förbi',
         'Halloween: häxa, pumpalyktor och spöken. Kortkommandon fungerar från alla program',
         'Nyår: konfetti, raketer och nedräkning. Strömsparläge för din bärbara dator',
         'Karneval: ett tåg längs skärmens nederkant, och inställningarna följer temats färger')
  de = @('Weihnachten: Schnee auf deinen Fenstern, der Weihnachtsmann am Himmel und sechs Themen zur Auswahl',
         'Herbst: Blätter, Wildgänse, Drachen und Vogelscheuche. Du bestimmst, wie viel fällt',
         'Tag der Toten: Tagetesblüten, Schmetterlinge und Calacas. Wähle, wer vorbeikommt',
         'Halloween: Hexe, Kürbislaternen und Gespenster. Tastenkürzel funktionieren aus jedem Programm',
         'Silvester: Konfetti, Raketen und Countdown. Stromsparmodus für deinen Laptop',
         'Karneval: ein Umzug am unteren Bildschirmrand, und die Einstellungen folgen den Farben des Themas')
  nl = @('Kerst: sneeuw op je vensters, de Kerstman in de lucht en zes thema''s om uit te kiezen',
         'Herfst: bladeren, ganzen, een vlieger en een vogelverschrikker. Jij bepaalt hoeveel er valt',
         'Dag van de Doden: afrikaantjes, vlinders en calacas. Kies zelf wie er langskomt',
         'Halloween: een heks, pompoenlantaarns en spoken. Sneltoetsen werken vanuit elk programma',
         'Oud en nieuw: confetti, vuurpijlen en aftellen. Een energiebesparende modus voor je laptop',
         'Carnaval: een optocht langs de onderkant van het scherm, en de instellingen volgen de kleuren van het thema')
}
$utf8 = New-Object System.Text.UTF8Encoding $false
$done = @{}
foreach ($pick in $Picks.Split(',')) {
  $lang, $t, $tenths = $pick.Trim().Split('-')
  $t = [int]$t
  $src = Join-Path $From ("{0}-{1}-{2}-{3}.png" -f $lang, $t, $names[$t], $tenths)
  if (-not (Test-Path $src)) { "missing: $src"; continue }
  $dir = Join-Path $To $langDirs[$lang]
  New-Item -ItemType Directory -Force $dir | Out-Null
  Copy-Item $src (Join-Path $dir ("{0:00}-{1}.png" -f ($t + 1), $names[$t])) -Force
  $done[$lang] = $dir
}
foreach ($lang in $done.Keys) {
  $lines = for ($i = 0; $i -lt 6; $i++) { "{0:00}-{1}.png`t{2}" -f ($i + 1), $names[$i], $captions[$lang][$i] }
  [IO.File]::WriteAllLines((Join-Path $done[$lang] 'captions.txt'), $lines, $utf8)
  "{0}: {1} pictures" -f $langDirs[$lang], @(Get-ChildItem $done[$lang] -Filter *.png).Count
}
