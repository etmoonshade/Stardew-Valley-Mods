# Build a release copy into the test builds folder, and prove what landed there.
#
# Always a CLEAN build. An incremental build of unchanged sources was observed to produce
# a different binary from a clean one on 2026-11-25, which makes a hash comparison
# meaningless unless both sides are built the same way. Two clean builds ARE byte
# identical here, so with --no-incremental the hash is worth something.
#
# Note what the hash does and does not prove. Comparing bin\ against the deployed folder
# straight after a deploy only proves the copy succeeded - they are the same file. The
# check that matters is the one below: build clean from the current source, then compare.
#
#   .\tools\deploy.ps1
#   .\tools\deploy.ps1 -Destination "D:\somewhere else"

param(
    [string] $Destination = "C:\Mod Work\Stardew Valley\Test Builds and Releases",
    [string] $FolderName = "Bulk Processing",
    [string] $Configuration = "Debug"
)

$ErrorActionPreference = "Stop"
$project = Split-Path -Parent $PSScriptRoot

# -LiteralPath on EVERY path cmdlet below, without exception. This project lives under a
# folder called "[CP] Bulk Processing", and to PowerShell "[CP]" is a wildcard character
# class matching one C or one P - so a plain Set-Location on it fails with "because it
# does not exist", which reads like a missing folder rather than a quoting problem.
Set-Location -LiteralPath $project

Write-Output "Clean build..."
dotnet build -v q --nologo --no-incremental -c $Configuration `
    -p:EnableModDeploy=true `
    -p:GameModsPath="$Destination" `
    -p:ModFolderName="$FolderName"

if ($LASTEXITCODE -ne 0)
{
    throw "build failed"
}

$target = Join-Path $Destination $FolderName
$built = Join-Path $project "bin\$Configuration\net6.0\BulkProcessing.dll"
$shipped = Join-Path $target "BulkProcessing.dll"

$a = (Get-FileHash -LiteralPath $built -Algorithm SHA256).Hash
$b = (Get-FileHash -LiteralPath $shipped -Algorithm SHA256).Hash

Write-Output ""
Write-Output "built    $a"
Write-Output "deployed $b"

if ($a -ne $b)
{
    throw "the deployed DLL does not match the build that just produced it"
}

$files = (Get-ChildItem -LiteralPath $target -Recurse -File).Count
Write-Output ""
Write-Output "$target"
Write-Output "  $files files, DLL $($a.Substring(0,16))"

# The definitions, translations and sprites that went with it, checked in place rather
# than in the source tree - the copy is what gets carried to the test machine.
Write-Output ""
$validator = Join-Path $project "tools\validate\bin\Debug\net10.0\validate.dll"
if (Test-Path -LiteralPath $validator)
{
    dotnet $validator $target
}
else
{
    Write-Output "validator not built; run: dotnet build tools\validate"
}
