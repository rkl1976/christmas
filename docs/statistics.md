# Optional daily statistics

Reporting requires explicit opt-in. The StatsV2 and StoreStatsV2 keys deliberately ignore preview consent.
The server requires global and per-app enablement. Use isolated JULE_SETTINGS in tests.
Run tools/test-stats.ps1 from Windows PowerShell after building, then repeat with -Store.

The client uses the real UTC day, independent of the seasonal test clock. It records the attempt
before dispatch and never queues a retry or replays missed days. An unsuccessful save or restoring
old settings can cause duplicate estimates. The random report ID is generated in memory only.
Non-packaged builds report the GitHub channel. Manual copies of a binary cannot be distinguished.
Only allowlisted language and theme values leave the client. The endpoint rejects extra properties.
Changes to the purpose or data fields require a new consent key.
