# Makes the mod's models and packs them for the game:
#   1. each models/*.py in Blender (headless): <name>.fbx, <name>_looks.txt (its parts' colours, its icon's view) and a check picture
#   2. those into the Unity project's Assets/IoV; Unity (batch mode, the game's colour space: linear) draws the icons in the game's own materials and builds the asset bundle iov_models; then opens it as the mod does, and draws each model's sheet (standing, lying either way, from behind, its icon) for looking at
#   3. the bundle into models/bundle/iov_models, which build.ps1 puts inside the dll
# Blender and the Unity editor (the game's own Unity version, 6000.0.85f2) are needed only for this, not for build.ps1.
param(
    [string]$Blender = "C:\Blender\blender.exe",
    [string]$Unity = "C:\UnityModel\6000.0.85f2\Editor\Unity.exe",
    [string]$Project = (Join-Path $env:USERPROFILE "vhm\iov-unity"),
    [string]$Previews = (Join-Path $env:TEMP "iov-model-previews")
)
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$assets = Join-Path $Project "Assets\IoV"
$editor = Join-Path $Project "Assets\Editor"
New-Item -ItemType Directory -Force $assets, $editor, $Previews | Out-Null
Copy-Item (Join-Path $root "unity\IoVBuild.cs"), (Join-Path $root "unity\IoVRender.cs") $editor -Force

foreach ($script in Get-ChildItem $root -Filter *.py | Where-Object { -not $_.Name.StartsWith("_") })
{
    $name = $script.BaseName
    # (the last run's files out of the way first: a script that fails must not leave its old model standing in)
    Remove-Item (Join-Path $Previews "$name.fbx"), (Join-Path $Previews "${name}_looks.txt") -ErrorAction SilentlyContinue
    & $Blender --background --factory-startup --python $script.FullName -- $Previews | Out-Null
    if (-not (Test-Path (Join-Path $Previews "$name.fbx"))) { throw "Blender made no $name.fbx" }
    Copy-Item (Join-Path $Previews "$name.fbx") $assets -Force
    if (-not (Test-Path (Join-Path $Previews "${name}_looks.txt"))) { throw "Blender wrote no ${name}_looks.txt" }
    Copy-Item (Join-Path $Previews "${name}_looks.txt") $assets -Force
    Write-Output "Made $name (previews in $Previews)"
}

$log = Join-Path $Previews "unity.log"
& $Unity -batchmode -quit -projectPath $Project -executeMethod IoVBuild.Build -logFile $log | Out-Null
Select-String -Path $log -Pattern "IoV icon" | ForEach-Object { Write-Output $_.Line }
$bundle = Join-Path $Project "Bundles\iov_models"
if (-not (Test-Path $bundle)) { throw "Unity made no bundle; see $log" }
# opened the way the mod opens it, and each model and icon looked for in it
Copy-Item (Join-Path $root "unity\IoVCheck.cs") $editor -Force
$check = Join-Path $Previews "unity-check.log"
& $Unity -batchmode -quit -nographics -projectPath $Project -executeMethod IoVCheck.Check -logFile $check | Out-Null
$checked = Select-String -Path $check -Pattern "IoV check" | ForEach-Object { $_.Line }
$checked | ForEach-Object { Write-Output $_ }
if (-not $checked -or ($checked | Where-Object { $_ -match "MISSING|doesn't open" })) { throw "The bundle failed its check; see $check" }
# and each model drawn as the game draws it (Renders, for looking at before anyone plays it)
$render = Join-Path $Previews "unity-render.log"
& $Unity -batchmode -quit -projectPath $Project -executeMethod IoVRender.Render -logFile $render | Out-Null
Select-String -Path $render -Pattern "IoV render" | ForEach-Object { Write-Output $_.Line }
Copy-Item (Join-Path $Project "Renders\*_sheet.png") $Previews -Force
$out = Join-Path $root "bundle"
New-Item -ItemType Directory -Force $out | Out-Null
Copy-Item $bundle (Join-Path $out "iov_models") -Force
Write-Output ("Bundle: " + (Join-Path $out "iov_models") + " (" + [math]::Round((Get-Item $bundle).Length / 1KB) + " KB)")
