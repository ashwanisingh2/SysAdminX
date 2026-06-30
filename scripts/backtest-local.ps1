$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $repoRoot 'SysAdminX.sln'
$project = Join-Path $repoRoot 'src\SysAdminX\SysAdminX.csproj'

Write-Host '1/5 dotnet --info'
dotnet --info | Out-Host

Write-Host '2/5 Restore'
dotnet restore $solution

Write-Host '3/5 Release build'
dotnet build $solution -c Release --no-restore

Write-Host '4/6 Test core services'
$tests = Join-Path $repoRoot 'tests\SysAdminX.Tests\SysAdminX.Tests.csproj'
dotnet test $tests -c Release --verbosity normal

Write-Host '5/6 Portable publish smoke test'
dotnet publish $project -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:PublishTrimmed=false

$exe = Join-Path $repoRoot 'src\SysAdminX\bin\Release\net8.0-windows\win-x64\publish\SysAdminX.exe'
if (-not (Test-Path $exe)) {
  throw "Publish failed: $exe was not created."
}

Write-Host '6/6 Output verification'
Get-Item $exe | Select-Object FullName, Length, LastWriteTime | Format-List
Write-Host 'Backtest completed successfully.' -ForegroundColor Green
