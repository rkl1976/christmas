# Privacy policy: Desktop Hygge (Microsoft Store)

*Last updated: 27 December 2026*

Desktop Hygge is the Microsoft Store version of JuleHygge, a seasonal overlay that draws snow, Christmas lights
and small figures on your desktop.

## What the app collects

The released Store app does not send usage statistics. Updates come through Microsoft Store.

## Optional statistics in development builds

Reporting is off by default. It requires both a separate preview flag and your explicit permission.
You can withdraw permission at any time using the same statistics switch. Withdrawal stops future
reports. An already submitted report cannot be linked back to your installation for individual removal.

To estimate daily use, the app can send one HTTPS request per UTC day to the developer's
Cloudflare Worker. It contains the app name, version, operating system family, distribution
channel, selected theme, interface language and a fresh random report ID. The app stores your
choice and the day of the last attempt locally. It sends no account, hardware identifier,
window title or screen content. Cloudflare processes network information such as the IP address
to handle the request. The statistics database has no IP address field. Collection is currently
disabled on the server. When enabled, a daily job is designed to replace individual reports
with category counts after the UTC day ends. If processing fails, deletion waits for a successful run.

## Local features

- **Your windows:** to let snow settle on top of your open windows, the app reads where your windows are on the
  screen and what kind of window they are. It only uses this in memory while it runs, to draw the snow. It never
  reads what is inside your windows, and it never saves or sends any of it.
- **Settings** (your choices in the menu) are saved in a small file in the app's own folder on your PC.
- **Error log:** if the app hits an error, it writes a short technical note (the error message, no personal
  data) to a file in your PC's temporary folder. It stays on your PC.

## The Microsoft Store

Microsoft handles downloads, updates and payments through the Store under its own privacy statement:
<https://privacy.microsoft.com/privacystatement>. The developer does not receive information about you from these.

## Children

Reporting is off by default for all users. Parents and guardians should keep it disabled for children.

## Changes and contact

If this policy changes, the new version will be posted here with a new date. Questions:
<https://github.com/rkl1976/christmas/issues>.

---

## Privatlivspolitik (dansk)

Den udgivne Store-app sender ingen brugsstatistik. I testversioner kræver deling både en særskilt
testindstilling og dit samtykke. Du kan altid slå fremtidig deling fra samme sted. Appen gemmer
dit valg og datoen for seneste forsøg lokalt. For at måle daglig brug kan udvikleren via Cloudflare
modtage appnavn, version, platform, distributionskanal, tema, sprog og et nyt tilfældigt dags-ID
én gang pr. UTC-døgn. Cloudflare behandler IP-adressen ved forbindelsen. Statistikdatabasen har
intet IP-felt. Serveren modtager i øjeblikket ingen statistik. Ved aktivering erstatter en daglig
kørsel enkeltrapporter med optællinger efter døgnets afslutning. Ved fejl afventer sletningen
næste vellykkede kørsel. Indsendte rapporter kan ikke genfindes ud fra din installation.
Lad deling være slået fra for børn.

Appen læser vinduernes placering lokalt for at tegne sne. Den sender hverken vinduestitler eller
skærmindhold. Microsoft håndterer download, opdatering og betaling.
Spørgsmål: <https://github.com/rkl1976/christmas/issues>.
