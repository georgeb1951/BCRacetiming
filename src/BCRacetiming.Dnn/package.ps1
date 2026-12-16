# Builds the DNN install package: .\package.ps1  ->  ..\..\dist\BCRacetiming_01.00.00_Install.zip
# Install it in DNN under Settings > Extensions > Install Extension.
param([string]$Configuration = "Release")
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
dotnet build "$here\BCRacetiming.Dnn.csproj" -c $Configuration
$out   = Join-Path $here "bin\$Configuration\net48"
$stage = Join-Path $env:TEMP "bcrt_pkg"
$dist  = Join-Path $here "..\..\dist"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path "$stage\bin", "$stage\Providers\DataProviders\SqlDataProvider", $dist | Out-Null
Copy-Item "$out\BCRacetiming.Dnn.dll", "$out\BCRacetiming.Core.dll" "$stage\bin"
Copy-Item "$here\Providers\DataProviders\SqlDataProvider\*.SqlDataProvider" "$stage\Providers\DataProviders\SqlDataProvider"
New-Item -ItemType Directory -Force -Path "$stage\js" | Out-Null
Copy-Item "$here\View.ascx", "$here\module.css", "$here\BCRacetiming.dnn" $stage
Copy-Item "$here\js\leaderboard.js" "$stage\js"
$zip = Join-Path $dist "BCRacetiming_01.00.00_Install.zip"
Remove-Item $zip -ErrorAction SilentlyContinue
Compress-Archive -Path "$stage\*" -DestinationPath $zip
Write-Host "Package: $zip"
