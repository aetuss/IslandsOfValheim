# Writes drafts\Isle_Meadows_2.json: the Meadows eagle pillar (3.0.0). x east, z north, in the islet's own space;
# heights above the islet's ground, or over the sea ("aboveSea") for what is fitted to the measured rock.
# The pillar's place, size and the isle's shape (src/IsletIsles.cs, Number 2) are what models/eaglepillar.py was fitted
# to (its probe, models/data/eaglepillar_probe.tsv): change any of them and the probe and the model must be made again.
param([string]$Out = (Join-Path $PSScriptRoot "..\..\drafts\Isle_Meadows_2.json"))
Add-Type -AssemblyName System.Numerics
$inv = [Globalization.CultureInfo]::InvariantCulture
function F($v) { ([math]::Round([double]$v, 4)).ToString("0.####", $inv) }
$lines = New-Object System.Collections.Generic.List[string]
function Add-Thing([string]$kind, [string]$prefab, [double]$x, [double]$z, [double]$yaw = 0, [double]$above = 0, $pitch = 0, $roll = 0, [string]$extra = "") {
    if ($pitch -is [string]) { $extra = $pitch; $pitch = 0 }
    $d = [math]::PI / 180
    $q = [System.Numerics.Quaternion]::CreateFromYawPitchRoll($yaw * $d, [double]$pitch * $d, [double]$roll * $d)
    $lines.Add("    {""kind"": ""$kind"", ""prefab"": ""$prefab"", ""x"": $(F $x), ""y"": 0, ""z"": $(F $z), ""yaw"": $(F $yaw), ""qx"": $(F $q.X), ""qy"": $(F $q.Y), ""qz"": $(F $q.Z), ""qw"": $(F $q.W), ""aboveGround"": $(F $above)$extra, ""keep"": 1}")
}
function Marker([string]$name, [double]$x, [double]$z, [double]$radius) {
    $lines.Add("    {""kind"": ""marker"", ""prefab"": ""$name"", ""x"": $(F $x), ""y"": 0, ""z"": $(F $z), ""yaw"": 0, ""qx"": 0, ""qy"": 0, ""qz"": 0, ""qw"": 1, ""aboveGround"": 0, ""radius"": $(F $radius), ""keep"": 1}")
}

# where the pillar stands: on the islet's steep west shore (the deep water on its west-north-west, under the jumping
# plank; its walkway's foot on the land, on its south-south-west)
$PX = -15.0; $PZ = 1.0

# the core: the pillar, its walkway and nest (nothing of them broken, the ground round its foot not dug)
Marker "CORE" $PX $PZ 7.5

# the pillar (the game's rock, made slimmer and lower; its foot 0.113 under the sea, as it stood when measured), and our
# walkway and nest fitted to it, both at the same place, both unturned
Add-Thing "static" "HeathRockPillar" $PX $PZ 0 0 ', "sx": 0.7, "sy": 0.55, "sz": 0.7, "aboveSea": -0.113'
Add-Thing "prop" "IoV_Prop_EaglePillar" $PX $PZ 0 0 ', "aboveSea": 0'

# in the nest (its floor at x -0.5, z -2.5, 24.48 over the sea, 1.55 round): what the birds gathered
# (the sea chest in its middle, the coins and amber the birds brought round it, between the eggs: 20, 140, 250 degrees)
$NX = $PX - 0.5; $NZ = $PZ - 2.5
function Nest-At([double]$a, [double]$r) { @(($NX + $r * [math]::Sin($a * [math]::PI / 180)), ($NZ + $r * [math]::Cos($a * [math]::PI / 180))) }
Add-Thing "prop" "IoV_SeaChest_Meadows" $NX $NZ 160 0 ', "aboveSea": 24.48'
$p = Nest-At 80 0.95; Add-Thing "pickable" "IoV_Pickable_NestCoins" $p[0] $p[1] 35 0 ', "aboveSea": 24.5'
$p = Nest-At 320 0.95; Add-Thing "pickable" "IoV_Pickable_NestCoins" $p[0] $p[1] 200 0 ', "aboveSea": 24.5, "chance": 0.7'
$p = Nest-At 200 0.95; Add-Thing "pickable" "IoV_Pickable_NestAmber" $p[0] $p[1] 120 0 ', "aboveSea": 24.5'
$p = Nest-At 285 1.2; Add-Thing "pickable" "IoV_Pickable_NestAmberPearl" $p[0] $p[1] 0 0 ', "aboveSea": 24.5, "chance": 0.35'

# gulls wheeling round its top and over the reef
Add-Thing "prop" "IoV_Spawner_Gull" ($PX + 3.5) ($PZ + 2.5) 0 0 ', "aboveSea": 27'
Add-Thing "prop" "IoV_Spawner_Gull" 9 -12 0 2

# The rest of the islet is dressed by the rules like any simple isle (the live tour's "dress", IsleDresser): what is
# written here is kept ("keep": 1) and the plants and rocks go round it. (The user, 2026-12-20: the gatherers' camp,
# the baskets, ropes, fallen planks, the mooring post and the feathers taken off: "ne alaka?")
$sb = New-Object System.Text.StringBuilder
[void]$sb.Append("{`n  ""name"": ""Isle_Meadows_2"",`n  ""islet"": ""Isle_Meadows_2"",`n  ""rev"": 1,`n  ""tool"": ""make_isle_meadows_2.ps1 (the eagle pillar)"",`n  ""count"": $($lines.Count),`n  ""objects"": [`n")
for ($i = 0; $i -lt $lines.Count; $i++) { [void]$sb.Append($lines[$i]); [void]$sb.Append($(if ($i -lt $lines.Count - 1) { ",`n" } else { "`n" })) }
[void]$sb.Append("  ]`n}`n")
[IO.File]::WriteAllText($Out, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
"wrote $($lines.Count) entries to $Out"
