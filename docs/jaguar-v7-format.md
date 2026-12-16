# Jaguar V7 file format (working notes, from George's 5K and PBRBV samples)

All three files: UTF-8 with BOM, CRLF, comma-separated, **no header row**, blank text fields are a single space, unused numbers are 0. Each file is a full snapshot (rewritten in place), not an append log.

## CurrentRaceDataV7.csv (the race "database"), 34 columns, one row per bib
| # | Meaning (inferred) | Example |
|---|---|---|
| 1 | Bib | 2304 |
| 2 | First name | QUENTIN |
| 3 | Last name | QUINTANA |
| 4 | GunStart (time of day) | 09:00:03.308 |
| 5 | ChipStart (time of day, 0 when no start mat) | 0 |
| 6-15 | Split1 to Split10 (time of day) | 0 |
| 16 | Adjustment time | 0 |
| 17 | Finish (time of day) | 09:21:24.026 |
| 18 | GunElapsed | 00:21:20.718 |
| 19 | ChipElapsed (0 when no chip start) | 0 |
| 20 | Age | 29 |
| 21 | Division name (matches DivisionsV7; also DNF/DNS/DQ) | 5K |
| 22 | Gender M/F | M |
| 23 | City | Loveland |
| 24 | State | CO |
| 25 | TeamName | |
| 26 | TeamOrder | |
| 27 | SMSPhone (PRIVATE) | |
| 28 | Email (PRIVATE) | |
| 29 | Chip id | |
| 30 | UserField1 | |
| 31 | UserField2 (5K: emergency contact name, PRIVATE) | |
| 32 | UserField3 (5K: emergency contact phone, PRIVATE) | |
| 33 | IYRaceID (ItsYourRace registration id) | 9950554 |
| 34 | LastSeen: last timing point read, e.g. "Finish" | Finish |

Column names matched to Jaguar's grid and column-chooser screenshots (2026-12-15); order of 16 and 19-34 inferred from the data and the chooser order, high confidence. UserFields are free-form: treat all three as private and never display them.

Rows with a bib but no name (e.g. 610) are unassigned-bib crossings. Unfinished racers have 0 in cols 17-18.

## DivisionsV7.csv: 201 slots (0-200) + footer line "Division Settings File"
`index, name, ageGroupSet (A-G), 0, blank, blank, 60, mode ("Finish Only"/"None")`. Blank name = unused slot. DNF/DNS/DQ are "status divisions": a racer moved there is out of the results.

## AgeGroupsV7.csv: 26 age-group rows x 7 sets = 182 rows, 7 trailer rows, footer "Age Group Settings File - V4X"
Rows are grouped by age-group number (0-25); within each group the 7 rows are sets A, B, C, D, E, F, G (the tabs in Jaguar's Age Group screen). Columns: `groupNo, groupNo, maleLabel, maleMin, maleMax, femaleLabel, femaleMin, femaleMax`. Blank label or 0 ages = unused.
Example (PBRBV): set A = 13&U, 14-18, 19-29, 30-39 ... 70+; set B = 9&U, 10-14, 15-19, 20-29 ... 70+; set C = 15-19, 20-29 ... 70+. Divisions pick their set by letter (VPBR=B, 10k/22k=A, 44k=C).
Trailer rows (one per set A-G, 14 numbers) are probably the "Top Finishers and Masters" settings: for male and female, top finishers to exclude from age group reports, plus start age and count for Masters, Grand Masters and Senior Masters. Exact column order still to confirm.
Set A is also the default for age group reports not filtered by division.

## Rules confirmed by George (2026-12-15)
- A racer in a DNS/DNF/DQ division is excluded even if status says Finish (stray chip read or uncleared "last seen").
- Show both gun time and chip time in phase one.
- Jaguar supports up to 10 split points.

## Still open
- Trailer column order for masters settings.

## Race-day laptops (George, 2026-12-15)
One laptop at the start, one per split point, one at the finish. Each runs Jaguar and writes its own CurrentRaceDataV7.csv.
Confirmed: everything keys on bib. Split laptops may or may not have racer info. The finish laptop and the optional reporting laptop have the full race info. The site merges by bib: each laptop is registered with a role (Start / Split N / Finish / Reporting); a Start or Split laptop contributes only its own timing column(s); roster fields and finish times come from Finish or Reporting (Reporting wins when present, since corrections are made there). This works whether or not Jaguar syncs between laptops.

## File transfer recommendation
A small Windows tray app ("BCRT Uploader") on each laptop watches the Jaguar data folder, and when CurrentRaceDataV7.csv changes (debounced a few seconds) it POSTs the file over HTTPS to the DNN module's upload endpoint with the event's upload key and the laptop's role. It queues and retries when the connection drops (cell hotspot at remote sites). Private columns (email, phones, emergency contact) are stripped on the laptop before sending. The site never needs to reach into the laptops.

Update (George): Jaguar can merge split data into the finish or reporting laptop. But George says merging in Jaguar is NOT always possible. So the site-side role-based merge by bib (above) is a phase one requirement: every laptop runs the uploader. When a merged file does arrive from finish/reporting, it simply also carries split times; per-column rule: a non-zero time from the laptop that owns that point wins, else the finish/reporting value.

## Platform facts (checked 2026-12-15)
DNN 10 requires .NET Framework 4.8; SQL Server 2017/2019/2022 or Azure SQL; VS 2022 or 2026. Latest DotNetNuke.Core NuGet: 10.4.1 (targets net48).

## From DefaultSettings.csv (George, 2026-12-15)
- Jaguar's live files sit in `C:\CurrentRaceV7\`; it also keeps `C:\CurrentRaceLogsV7\AutoMerge\CurrentRaceDataV7.csv` and `C:\CurrentRaceV7\Reports\MergeData\MergedData.csv` (merge outputs).
- A real triathlon row confirms the 34-column map: GunStart 0, ChipStart set, Split1-4 used, Finish set, GunElapsed 0, ChipElapsed set (col 19), SMSPhone col 27, Email col 28, UserField1 = registration source, UserField2 = wave text, IYRaceID col 33. So gun time can be missing: the ranker falls back to chip time.
- DefaultSettings holds per-division wave start times (e.g. "MS Boys 3500,09:10:00") and the age-group set tab names (A is named "5k" in this file). Possible later use: gun time from division start when GunStart is 0.
- DefaultSettings also holds credentials and network details, so it should never be uploaded to the site.
- The "Top Finishers and Masters" values are not in DefaultSettings; still expected in the AgeGroupsV7 trailer.
