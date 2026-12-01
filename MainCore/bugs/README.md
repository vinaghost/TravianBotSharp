# MainCore - logical bug report (not fixed yet)

Found by static review of the `MainCore` project. Each file describes one bug: location, what can go
wrong, and why. Line numbers refer to the code at the time of the scan. Status was re-checked against main after the last merge: bugs 01, 02, 03, 04, 05, 06, 07, 08, 09, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22 and 23 are fixed (✅ DONE); the rest are still open.

| # | Severity | Status | Bug |
|---|----------|--------|-----|
| 01 | High | ✅ DONE | [Logout detection drops the original task](01-logout-detection-drops-original-task.md) |
| 02 | High | ✅ DONE | [Account loop dies / executing state stuck on exception](02-timer-loop-dies-and-executing-state-stuck-on-exception.md) |
| 03 | High | ✅ DONE | [Task list not thread-safe](03-task-list-not-thread-safe.md) |
| 04 | Medium | ✅ DONE | [StopCurrentTask race / infinite wait](04-stop-current-task-race-and-possible-infinite-wait.md) |
| 05 | Medium | ✅ DONE | [Unhandled failed result leaves task in place](05-failed-result-without-handled-error-leaves-task-in-place.md) |
| 06 | High | ✅ DONE | [Prerequisite reschedule uses stale error list](06-prerequisite-reschedule-uses-stale-error-list.md) |
| 07 | Medium | ✅ DONE | [Upgrade failures fall through as success](07-upgrade-failures-fall-through-as-success.md) |
| 08 | Medium | ✅ DONE | [GetDorf picks first unordered job](08-getdorf-picks-first-unordered-job.md) |
| 09 | Medium | ✅ DONE | [Village list update deletes villages on partial parse](09-village-list-update-deletes-villages-on-partial-parse.md) |
| 10 | Medium | Open | [Village/Farm PK collision across accounts](10-village-and-farm-primary-key-collision-across-accounts.md) |
| 11 | Low/Medium | ✅ DONE | [OpenBrowser ignores Navigate result](11-open-browser-ignores-navigate-result.md) |
| 12 | Medium | ✅ DONE | [Static proxy state race](12-open-browser-static-proxy-state-race.md) |
| 13 | Medium | ✅ DONE | [Browser shutdown partial cleanup](13-chrome-browser-shutdown-partial-cleanup.md) |
| 14 | Low/Medium | ✅ DONE | [ChromeManager.Get race](14-chrome-manager-get-race.md) |
| 15 | Medium | ✅ DONE | [Adventure parsing empty list / TimeSpan overflow](15-adventure-parsing-empty-list-and-timespan-overflow.md) |
| 16 | Medium | ✅ DONE | [Train troop does not clamp amount](16-train-troop-does-not-clamp-amount-to-max.md) |
| 17 | Medium | ✅ DONE | [ParseInt sentinel -1 / malformed input](17-parseint-sentinel-minus-one-and-malformed-input.md) |
| 18 | Medium | ✅ DONE | [Time-when-enough-resource timeout / immediate retry](18-time-when-enough-resource-timeout-or-immediate-retry.md) |
| 19 | Medium | ✅ DONE | [NPC granary percent division by zero](19-npc-granary-percent-division-by-zero.md) |
| 20 | Medium | ✅ DONE | [NPC overflow ignores crop vs granary](20-npc-overflow-check-ignores-crop-vs-granary.md) |
| 21 | Low | ✅ DONE | [Remove by type does not notify UI](21-remove-by-type-does-not-notify-ui.md) |
| 22 | Medium | ✅ DONE | [ByName range exclusive max / missing row defaults](22-byname-range-exclusive-max-and-missing-row-defaults.md) |
| 23 | Medium | ✅ DONE | [Default settings fill is global](23-default-settings-fill-is-global-not-per-owner.md) |
| 24 | Medium | Open | [Job position shift not atomic / clears tracker](24-job-position-shift-not-atomic-and-clears-change-tracker.md) |
| 25 | Medium | Open | [Queue parsing unknown duration/name/hardcoded slot](25-queue-parsing-unknown-duration-name-and-hardcoded-slot.md) |
| 26 | Low/Medium | Open | [Prerequisite queue check ignores queued level](26-prerequisite-queue-check-ignores-queued-level.md) |
| 27 | Low/Medium | Open | [ToBuildingByLocation empty onclick](27-to-building-by-location-empty-onclick.md) |
| 28 | Low/Medium | Open | [Daily quest claims only first reward](28-daily-quest-claims-only-first-reward.md) |
| 29 | Low | Open | [Special upgrade delays not cancellable](29-special-upgrade-delays-not-cancellable.md) |
