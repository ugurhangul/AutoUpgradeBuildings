param([string]$GamePath)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'AutoUpgradeBuildings.csproj'
$dist = Join-Path $PSScriptRoot 'dist'
$version = ([xml](Get-Content $project)).Project.PropertyGroup.Version

$buildArgs = @('build', $project, '-c', 'Release', '--nologo', '-v', 'q')
if ($GamePath) { $buildArgs += "-p:GamePath=$GamePath" }
dotnet @buildArgs
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$mods = Join-Path $dist 'Mods'
New-Item -ItemType Directory -Force $mods | Out-Null
$dll = Join-Path $PSScriptRoot 'bin\Release\netstandard2.1\AutoUpgradeBuildings.dll'
Copy-Item $dll $dist -Force
Copy-Item $dll $mods -Force
Compress-Archive -Path $mods -DestinationPath (Join-Path $dist "AutoUpgradeBuildings-$version.zip") -Force
Get-ChildItem $dist -File | Select-Object Name, Length
