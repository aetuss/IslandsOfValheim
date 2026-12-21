# Makes the mod's models and packs them for the game:
#   1. each models/*.py in Blender (headless): <name>.fbx, <name>_looks.txt (its parts' colours, its icon's view) and a check picture
#   2. those into the Unity project's Assets/IoV; Unity (batch mode, the game's colour space: linear) draws the icons in the game's own materials and builds the asset bundle iov_models; then opens it as the mod does, and draws each model's sheet (standing, lying either way, from behind, its icon) for looking at
#   3. the bundle into models/bundle/iov_models, which build.ps1 puts inside the dll
# Blender and the Unity editor (the game's own Unity version, 6000.0.85f2) are needed only for this, not for build.ps1.
param(
    [string]$Blender = "C:\Blender\blender.exe",
    [string]$Unity = "C:\UnityModel\6000.0.85f2\Editor\Unity.exe",
    [string]$Project = (Join-Path $env:USERPROFILE "vhm\iov-unity"),
    [string]$Previews = (Join-Path $env:TEMP "iov-model-previews"),
    # (only these scripts made again, the rest kept as the last run made them in the Unity project: a full run makes
    # every model, some 10 minutes before a tour could start, 2026-12-13)
    [string[]]$Only = @(),
    # (how many Blenders at a time: two models take little longer than one)
    [int]$AtOnce = 2
)
$Only = @($Only | ForEach-Object { $_ -split "," } | Where-Object { $_ })
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$assets = Join-Path $Project "Assets\IoV"
$editor = Join-Path $Project "Assets\Editor"
New-Item -ItemType Directory -Force $assets, $editor, $Previews | Out-Null
Copy-Item (Join-Path $root "unity\IoVBuild.cs"), (Join-Path $root "unity\IoVRender.cs") $editor -Force

$todo = @(Get-ChildItem $root -Filter *.py | Where-Object { -not $_.Name.StartsWith("_") } | Where-Object { -not ($Only.Count -gt 0 -and $Only -notcontains $_.BaseName -and (Test-Path (Join-Path $assets "$($_.BaseName).fbx"))) })
$making = @()
foreach ($script in $todo)
{
    $name = $script.BaseName
    # (the last run's files out of the way first: a script that fails must not leave its old model standing in)
    Remove-Item (Join-Path $Previews "$name.fbx"), (Join-Path $Previews "${name}_looks.txt"), (Join-Path $Previews "${name}_skin.txt"), (Join-Path $Previews "${name}_tex.png"), (Join-Path $Previews "${name}_*_tex.png"), (Join-Path $Previews "${name}_glow.png"), (Join-Path $Previews "${name}_metal.png"), (Join-Path $Previews "${name}_iconshape.fbx") -ErrorAction SilentlyContinue
    while (@($making | Where-Object { -not $_.HasExited }).Count -ge $AtOnce) { Start-Sleep -Milliseconds 300 }
    $p = Start-Process $Blender -ArgumentList "--background --factory-startup --python `"$($script.FullName)`" -- `"$Previews`"" -RedirectStandardOutput (Join-Path $Previews "${name}_blender.log") -PassThru -WindowStyle Hidden
    $null = $p.Handle
    $making += $p
}
$making | ForEach-Object { $_.WaitForExit() }
foreach ($script in $todo)
{
    $name = $script.BaseName
    if (-not (Test-Path (Join-Path $Previews "$name.fbx"))) { throw "Blender made no $name.fbx" }
    Copy-Item (Join-Path $Previews "$name.fbx") $assets -Force
    if (-not (Test-Path (Join-Path $Previews "${name}_looks.txt"))) { throw "Blender wrote no ${name}_looks.txt" }
    Copy-Item (Join-Path $Previews "${name}_looks.txt") $assets -Force
    # (a worn model's skin: its triangles on the body's bones, models/_garment.py)
    Remove-Item (Join-Path $assets "${name}_skin.txt"), (Join-Path $assets "${name}_tex.png"), (Join-Path $assets "${name}_*_tex.png"), (Join-Path $assets "${name}_glow.png"), (Join-Path $assets "${name}_metal.png"), (Join-Path $assets "${name}_iconshape.fbx") -ErrorAction SilentlyContinue
    if (Test-Path (Join-Path $Previews "${name}_iconshape.fbx")) { Copy-Item (Join-Path $Previews "${name}_iconshape.fbx") $assets -Force }  # (a garment's worn shape, for its icon only)
    if (Test-Path (Join-Path $Previews "${name}_tex.png")) { Copy-Item (Join-Path $Previews "${name}_tex.png") $assets -Force }
    Get-ChildItem $Previews -Filter "${name}_*_tex.png" | Copy-Item -Destination $assets -Force  # (a model's further pictures of its own: the lighthouse's wood and shingles)
    if (Test-Path (Join-Path $Previews "${name}_glow.png")) { Copy-Item (Join-Path $Previews "${name}_glow.png") $assets -Force }  # (its painted glow, if any)
    if (Test-Path (Join-Path $Previews "${name}_metal.png")) { Copy-Item (Join-Path $Previews "${name}_metal.png") $assets -Force }  # (armour's bare metal, if any)
    if (Test-Path (Join-Path $Previews "${name}_skin.txt")) { Copy-Item (Join-Path $Previews "${name}_skin.txt") $assets -Force }
    Write-Output "Made $name (previews in $Previews)"
}

# Assets/IoV holds only this run's models (a removed or renamed one must not stay in the bundle), and the last
# bundle is gone before Unity builds (a failed build must not leave the old one to be checked and shipped:
# Fable's review, 2026-12-11)
$names = @(Get-ChildItem $root -Filter *.py | Where-Object { -not $_.Name.StartsWith("_") } | ForEach-Object { $_.BaseName })
Add-Type -AssemblyName Microsoft.VisualBasic
foreach ($file in Get-ChildItem $assets -File)
{
    $base = ($file.Name -replace '\.meta$', '' -replace '\.[^.]+$', '') -replace '(_[a-z]+_tex|_iconshape|_icon|_looks|_skin|_tex|_glow|_metal)$', ''
    if ($names -notcontains $base) { [Microsoft.VisualBasic.FileIO.FileSystem]::DeleteFile($file.FullName, 'OnlyErrorDialogs', 'SendToRecycleBin'); Write-Output "Removed from the Unity project: $($file.Name)" }
}
# the land fights' music (models/music/*.ogg) into the bundle too, in a folder of its own (Assets/IoVMusic: the model
# clean-up above doesn't touch it), so the mod loads it from the dll and needs no web request for a file of its own
# (Hexium's scan held 2.4.0 for UnityWebRequest, 2026-12-14); this run's pieces only
$music = Join-Path $Project "Assets\IoVMusic"
New-Item -ItemType Directory -Force $music | Out-Null
$pieces = @(Get-ChildItem (Join-Path $root "music") -Filter *.ogg | ForEach-Object { $_.BaseName })
# (every piece FightMusic asks for must be there, or that fight would quietly keep the game's music: Fable's review)
foreach ($want in "ketill_fight", "grimr_fight", "ormr_fight", "hafdis_fight") { if ($pieces -notcontains $want) { throw "models/music has no $want.ogg" } }
foreach ($file in Get-ChildItem $music -File)
{
    $base = $file.Name -replace '\.meta$', '' -replace '\.[^.]+$', ''
    if ($pieces -notcontains $base) { [Microsoft.VisualBasic.FileIO.FileSystem]::DeleteFile($file.FullName, 'OnlyErrorDialogs', 'SendToRecycleBin'); Write-Output "Removed from the Unity project: $($file.Name)" }
}
Copy-Item (Join-Path $root "music\*.ogg") $music -Force
$bundle = Join-Path $Project "Bundles\iov_models"
Remove-Item $bundle, "$bundle.manifest" -ErrorAction SilentlyContinue
$env:IOV_MODELS = $names -join ","
$env:IOV_MUSIC = $pieces -join ","
$log = Join-Path $Previews "unity.log"
& $Unity -batchmode -quit -projectPath $Project -executeMethod IoVBuild.Build -logFile $log | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Unity's build failed (exit $LASTEXITCODE); see $log" }
Select-String -Path $log -Pattern "IoV icon" | ForEach-Object { Write-Output $_.Line }
if (-not (Test-Path $bundle)) { throw "Unity made no bundle; see $log" }
# opened the way the mod opens it, and each model and icon looked for in it
Copy-Item (Join-Path $root "unity\IoVCheck.cs") $editor -Force
$check = Join-Path $Previews "unity-check.log"
& $Unity -batchmode -quit -nographics -projectPath $Project -executeMethod IoVCheck.Check -logFile $check | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Unity's check failed (exit $LASTEXITCODE); see $check" }
$checked = Select-String -Path $check -Pattern "IoV check" | ForEach-Object { $_.Line }
$checked | ForEach-Object { Write-Output $_ }
if (-not $checked -or ($checked | Where-Object { $_ -match "MISSING|doesn't open|NO LOOK|NO SOUND" })) { throw "The bundle failed its check; see $check" }
# and each model drawn as the game draws it (Renders, for looking at before anyone plays it)
$render = Join-Path $Previews "unity-render.log"
& $Unity -batchmode -quit -projectPath $Project -executeMethod IoVRender.Render -logFile $render | Out-Null
Select-String -Path $render -Pattern "IoV render" | ForEach-Object { Write-Output $_.Line }
Copy-Item (Join-Path $Project "Renders\*_sheet.png") $Previews -Force
$out = Join-Path $root "bundle"
New-Item -ItemType Directory -Force $out | Out-Null
Copy-Item $bundle (Join-Path $out "iov_models") -Force
Write-Output ("Bundle: " + (Join-Path $out "iov_models") + " (" + [math]::Round((Get-Item $bundle).Length / 1KB) + " KB)")
