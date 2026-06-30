$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'src\SysAdminX\SysAdminX.csproj'

Write-Host 'Restoring SysAdminX...'
dotnet restore $project

Write-Host 'Publishing portable single-file win-x64 EXE...'
dotnet publish $project `
  -c Release `
  -r win-x64 `
  --self-contained `
  -p:PublishSingleFile=true `
  -p:EnableCompressionInSingleFile=true `
  -p:PublishTrimmed=false

$publishDir = Join-Path $repoRoot 'src\SysAdminX\bin\Release\net8.0-windows\win-x64\publish'
Write-Host "Published to: $publishDir"
