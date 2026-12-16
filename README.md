# BC Race Timing

DNN 10 module for live race results from Innovative Timing Systems **Jaguar V7**.

## Solution layout (`BCRacetiming.sln`, Visual Studio 2022 or 2026)

| Project | Target | What it does |
|---|---|---|
| `src/BCRacetiming.Core` | netstandard2.0 | Parses Jaguar CSVs, strips private columns, merges laptops by bib, computes places |
| `src/BCRacetiming.Dnn` | net48 (DNN 10.4) | The DNN module: SQL scripts, upload API, results API, event admin screen |
| `src/BCRacetiming.Uploader` | net48 console | Runs on each timing laptop, sends changed Jaguar files to the site |
| `tests/BCRacetiming.Core.Tests` | net8.0 xUnit | Tests against an anonymized copy of a real 5K |

Jaguar's file format and the rules agreed so far are in [docs/jaguar-v7-format.md](docs/jaguar-v7-format.md).

## How data flows

1. Jaguar writes `CurrentRaceDataV7.csv`, `DivisionsV7.csv` and `AgeGroupsV7.csv` on each laptop.
2. `BCRTUploader.exe` notices a change, blanks email/phone/user fields, and POSTs the file over HTTPS to
   `/DesktopModules/BCRacetiming/API/Upload/File` with the event's upload key and the laptop's role.
3. The site keeps the latest file from every laptop and re-merges by bib: each timing point's own laptop
   wins for its time; names, age, division and finish come from Reporting, then Finish.
4. Places (overall, male, female, age group using the division's Jaguar age-group set) are computed on read
   and cached until the next upload. `GET /DesktopModules/BCRacetiming/API/Results/Leaderboard?eventId=1&view=overall|male|female|agegroup&race=5K`

## Install on the site

1. In Visual Studio, switch to **Release** and build. The install package appears at `dist/BCRacetiming_01.00.0x_Install.zip` (the version comes from `PackageVersionText` in the .csproj; keep it in step with `BCRacetiming.dnn`).
2. DNN: Settings > Extensions > Install Extension, upload the zip.
3. Add the "BC Race Timing" module to a page. As an admin you'll see **Add event**; save one to get its upload key.
4. Tick **Published** when results should be public, and click **Show on this page** to pin the event to that module
   (otherwise the module shows the newest published event). Pick a **Race shown on this page** to give each race its own page, e.g. one module each for the 5K, 10K and half. Each page can also set its own refresh seconds (blank uses the event setting).

## The leaderboard

Everyone sees race buttons (one per Jaguar division), then Overall, Overall Male, Overall Female and Age Groups,
plus a name/bib search. It refreshes every *Refresh seconds* set on the event, shows chip time only when it differs
from gun time, and keeps working (with a "retrying" note) if the connection drops. Times show to tenths.

## Set up a timing laptop

1. Copy `BCRTUploader.exe`, `BCRTUploader.exe.config` and `BCRacetiming.Core.dll` from `src/BCRacetiming.Uploader/bin/Release/net48` to the laptop.
2. Edit `BCRTUploader.exe.config`: event id and upload key (from the Manage screen), a laptop name, the role
   (`Start`, `Split1`..`Split10`, `Finish`, `Reporting`), and the Jaguar folder.
3. Run it. The first line says whether it reached the site.

## Run the tests

`dotnet test tests/BCRacetiming.Core.Tests`
