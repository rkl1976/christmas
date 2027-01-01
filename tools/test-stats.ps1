param([switch]$Store)
$ErrorActionPreference='Stop'
$env:JULE_STORE=if($Store){'1'}else{'0'}
$env:JULE_SETTINGS=Join-Path $env:TEMP ("consent-"+[guid]::NewGuid()+".ini")
$env:JULE_STATS_PREVIEW=$null
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path .\JuleHygge.exe).Path)
$type=$assembly.GetType("JuleHygge.Settings")
$key=if($Store){'StoreStatsV1'}else{'StatsV1'}
$other=if($Store){'StatsV1'}else{'StoreStatsV1'}
try {
  if($type::Load().StatsConsent){throw 'Default on'}
  Set-Content -LiteralPath $env:JULE_SETTINGS -Value "$other=1" -Encoding ASCII
  $cfg=$type::Load()
  if($cfg.StatsConsent){throw 'Consent from another channel'}
  $cfg.StatsConsent=$true
  $cfg.Save()
  $cfg=$type::Load()
  if(!$cfg.StatsConsent -or !(Select-String -Path $env:JULE_SETTINGS -Pattern "^$key=1$")){throw 'Consent missing'}
  $assembly.GetType('JuleHygge.DailyStats').GetMethod('Check').Invoke($null,@($cfg))
  if($cfg.StatsDay){throw 'Preview disabled'}
  $cfg.StatsConsent=$false
  $cfg.Save()
  if($type::Load().StatsConsent){throw 'Withdrawal failed'}
  Write-Output "$key OK"
} finally {
  if(Test-Path -LiteralPath $env:JULE_SETTINGS){Remove-Item -LiteralPath $env:JULE_SETTINGS}
}
