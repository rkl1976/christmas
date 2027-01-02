param([switch]$Store)
$ErrorActionPreference='Stop'
$env:JULE_STORE=if($Store){'1'}else{'0'}
$env:JULE_SETTINGS=Join-Path $env:TEMP ("consent-"+[guid]::NewGuid()+".ini")
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path .\JuleHygge.exe).Path)
$type=$assembly.GetType("JuleHygge.Settings")
$key=if($Store){'StoreStatsV2'}else{'StatsV2'}
$other=if($Store){'StatsV2'}else{'StoreStatsV2'}
try {
  if($type::Load().StatsConsent){throw 'Default on'}
  Set-Content -LiteralPath $env:JULE_SETTINGS -Value @("$other=1","StatsV1=1","StoreStatsV1=1") -Encoding ASCII
  $cfg=$type::Load()
  if($cfg.StatsConsent){throw 'Consent from another channel'}
  $cfg.StatsConsent=$true
  $cfg.Save()
  $cfg=$type::Load()
  if(!$cfg.StatsConsent -or !(Select-String -Path $env:JULE_SETTINGS -Pattern "^$key=1$")){throw 'Consent missing'}
  $cfg.StatsConsent=$false
  $assembly.GetType('JuleHygge.DailyStats').GetMethod('Check').Invoke($null,@($cfg))
  if($cfg.StatsDay){throw 'Reporting after withdrawal'}
  $cfg.Save()
  if($type::Load().StatsConsent){throw 'Withdrawal failed'}
  Write-Output "$key OK"
} finally {
  if(Test-Path -LiteralPath $env:JULE_SETTINGS){Remove-Item -LiteralPath $env:JULE_SETTINGS}
}
