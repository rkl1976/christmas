# Developer preview of optional daily statistics

The client requires both explicit permission and JULE_STATS_PREVIEW=1. The server independently
requires global and per-app enablement. Keep both disabled during development. For isolated tests
use JULE_SETTINGS with a temporary path and keep the preview flag unset. Never set it on CI.
Run tools/test-stats.ps1 from Windows PowerShell after building, then repeat with -Store.

The client uses the real UTC day, independent of the seasonal test clock. It records the attempt
before dispatch and never queues a retry or replays missed days. An unsuccessful save or restoring
old settings can cause duplicate estimates. The random report ID is generated in memory only.
Non-packaged builds report the GitHub channel. Manual copies of a binary cannot be distinguished.
Only allowlisted language and theme values leave the client. The endpoint rejects extra properties.
Changes to the purpose or data fields require a new consent key. Before general release review the
privacy statement, Store disclosures, infrastructure logs and retention. Keep the preview gate
until that review is complete.
