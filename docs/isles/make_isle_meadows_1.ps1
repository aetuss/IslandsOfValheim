# Writes drafts\Isle_Meadows_1.json: the Meadows fishing camp (3.0.0). x east, z north, in the islet's own space;
# heights above the islet's ground. Rotations from yaw (about up), pitch (about x) and roll (about z), in degrees,
# composed as Unity does (roll, then pitch, then yaw).
param([string]$Out = (Join-Path $PSScriptRoot "..\..\drafts\Isle_Meadows_1.json"))
Add-Type -AssemblyName System.Numerics
$inv = [Globalization.CultureInfo]::InvariantCulture
function F($v) { ([math]::Round([double]$v, 4)).ToString("0.####", $inv) }
$lines = New-Object System.Collections.Generic.List[string]
function Add-Thing([string]$kind, [string]$prefab, [double]$x, [double]$z, [double]$yaw = 0, [double]$above = 0, [double]$pitch = 0, [double]$roll = 0, [string]$extra = "") {
    $d = [math]::PI / 180
    $q = [System.Numerics.Quaternion]::CreateFromYawPitchRoll($yaw * $d, $pitch * $d, $roll * $d)
    $s = "    {""kind"": ""$kind"", ""prefab"": ""$prefab"", ""x"": $(F $x), ""y"": 0, ""z"": $(F $z), ""yaw"": $(F $yaw), ""qx"": $(F $q.X), ""qy"": $(F $q.Y), ""qz"": $(F $q.Z), ""qw"": $(F $q.W), ""aboveGround"": $(F $above)$extra}"
    $lines.Add($s)
}
function Marker([string]$name, [double]$x, [double]$z, [double]$radius) {
    $lines.Add("    {""kind"": ""marker"", ""prefab"": ""$name"", ""x"": $(F $x), ""y"": 0, ""z"": $(F $z), ""yaw"": 0, ""qx"": 0, ""qy"": 0, ""qz"": 0, ""qw"": 1, ""aboveGround"": 0, ""radius"": $(F $radius)}")
}

# the cores: the camp round the hearth, and the overturned boat (nothing of them broken, the ground under them not dug)
Marker "CORE" 0 1 7.5
Marker "CORE" 8 -9.4 4

# the hearth, still smouldering (it burns down and goes out); two logs to sit on
Add-Thing "prop" "fire_pit" 0.4 0.6 0 0 0 0 ', "fuel": 1'
Add-Thing "static" "wood_pole_log" -1.5 1.3 70 0.28 0 90
Add-Thing "static" "wood_pole_log" 1.6 -0.9 -20 0.28 0 90

# two nets hung out to dry between log posts (the posts' middles are their pivots: 1.11 m up)
foreach ($n in @(@(-3.6, 3.8, 0), @(2.6, 4.6, -25))) {
    $cx = $n[0]; $cz = $n[1]; $yaw = $n[2]; $r = $yaw * [math]::PI / 180
    $ox = 1.55 * [math]::Cos($r); $oz = -1.55 * [math]::Sin($r)
    Add-Thing "prop" "wood_pole_log" ($cx - $ox) ($cz - $oz) $yaw 1.11
    Add-Thing "prop" "wood_pole_log" ($cx + $ox) ($cz + $oz) $yaw 1.11
    Add-Thing "prop" "IoV_Prop_FishNet" $cx $cz $yaw 0
}

# the drying rack (ours: two A-frames, a ridge pole and two side poles, the catch hung over them in pairs)
Add-Thing "prop" "IoV_Prop_FishRack" -2.4 -2.8 8

# the boat (ours), overturned on the beach in the bay and propped along one side on a log, that side to the sea (who
# beaches in the bay sees the chest under it); the sea chest under it, its front to the sea, just in from the raised
# gunwale. (In the game the model's raised side is its -z, tour 6: Blender's +y comes out as -z; the chest's place
# under it (0, -0.22) in the boat's own space, its back clear of the low side.)
# (on the flat sand of the south-east beach, along it, z -11..-9 and x 4..12 the tour's map of the ground: at first it
# lay on the east edge, where the ground falls 2 m to the sea in 4, its sea side and the chest in the shallows, tour 7)
# (then a little up the sand, x 6..10 z -9.5 the flattest of it, the finer map: at z -9.9 its ends hung 0.6 m over
# the dips either side, tour 8)
$bx = 8.0; $bz = -9.4; $byaw = 2
$br = $byaw * [math]::PI / 180
Add-Thing "prop" "IoV_Prop_Rowboat" $bx $bz $byaw -0.08
Add-Thing "prop" "IoV_TreasureChest_Meadows" ($bx - 0.22 * [math]::Sin($br)) ($bz - 0.22 * [math]::Cos($br)) ($byaw + 180) 0
# the camp's things
Add-Thing "prop" "barrell" -1.2 3.1 10
Add-Thing "static" "barrell" -0.3 3.6 40 0.42 0 90
Add-Thing "prop" "bucket" 1.9 1.3 0
Add-Thing "static" "prop_wood_stack" -4.8 -0.6 15
Add-Thing "pickable" "Pickable_Branch" 3.0 -1.5 30
Add-Thing "pickable" "Pickable_Branch" -5.5 1.2 200
Add-Thing "pickable" "IoV_Pickable_Flint" 9.5 5.5 0

# the greydwarfs picking it over
Add-Thing "prop" "IoV_Spawner_Greydwarf" -4.5 -4.2 0
Add-Thing "prop" "IoV_Spawner_Greydwarf" 4.2 -3.6 0

# the islet itself: a beech on the cliff side, a young one, bushes, boulders; the fishing ground round it
Add-Thing "prop" "Beech1" -8.5 -2.5 30
Add-Thing "prop" "IoV_Beech_small1" 5.4 -5.0 140 -0.25
Add-Thing "prop" "IoV_Bush01" -7.0 5.0 0
Add-Thing "prop" "IoV_Bush01" 7.5 -3.0 90
Add-Thing "prop" "Rock_4" -7.5 -6.5 40 -0.45
Add-Thing "prop" "Rock_3" 8.5 7.0 10 -0.55
Add-Thing "prop" "Rock_4" -9.0 2.3 120 -0.5
Add-Thing "prop" "Rock_3" -3.0 -9.0 200 -0.55
Add-Thing "prop" "IoV_FishingGround_Meadows" 0 0 0

$sb = New-Object System.Text.StringBuilder
[void]$sb.Append("{`n  ""name"": ""Isle_Meadows_1"",`n  ""islet"": ""Isle_Meadows_1"",`n  ""rev"": 1,`n  ""tool"": ""make_isle_meadows_1.ps1 (the fishing camp)"",`n  ""count"": $($lines.Count),`n  ""objects"": [`n")
for ($i = 0; $i -lt $lines.Count; $i++) { [void]$sb.Append($lines[$i]); [void]$sb.Append($(if ($i -lt $lines.Count - 1) { ",`n" } else { "`n" })) }
[void]$sb.Append("  ]`n}`n")
[IO.File]::WriteAllText($Out, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
"wrote $($lines.Count) entries to $Out"
