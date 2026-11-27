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

# -LiteralPath on EVERY path cmdlet below, without exception. PowerShell treats square
# brackets in a path as a wildcard character class: this project used to live under
# "[CP] Bulk Processing", where "[CP]" matched one C or one P, and a plain Set-Location
# failed with "because it does not exist" - which reads like a missing folder rather than
# a quoting problem. The folder no longer has brackets, but -Destination is a parameter
# and the next person's path is not ours to assume.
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
#
# Built here first. It used to run whatever DLL happened to be in bin, which meant adding
# a check and then deploying reported the old check count and looked like the new checks
# had passed - observed on 2026-11-26, when nineteen new ladder checks silently did not
# run. A validator that can be stale is worse than none.
Write-Output ""
dotnet build -v q --nologo (Join-Path $project "tools\validate\validate.csproj")
if ($LASTEXITCODE -ne 0)
{
    throw "validator build failed"
}

$validator = Join-Path $project "tools\validate\bin\Debug\net10.0\validate.dll"
if (Test-Path -LiteralPath $validator)
{
    # Twice, because neither run is a superset of the other. The deployed folder has the
    # DLL, so the API visibility check can read it; the source tree has Framework/, so the
    # translation checks can read the lookups out of it. Running only the deployed folder
    # would leave the translation checks never firing on a deploy, which is the same as
    # not having them.
    dotnet $validator $target
    if ($LASTEXITCODE -ne 0)
    {
        throw "validation failed against the deployed folder"
    }

    Write-Output ""
    dotnet $validator $project
    if ($LASTEXITCODE -ne 0)
    {
        throw "validation failed against the source tree"
    }
}
else
{
    Write-Output "validator not built; run: dotnet build tools\validate"
}
