# Meadows_3_v3 (IoV_Large_Meadows_Land3_v3, the large island with the flagged tower): its 2.4 draft with 3.0.0's changes. One real
# jetty instead of three stubs, the guards' camp on the bare west beach, the yards filled, stones and drift on the shores.
. (Join-Path $PSScriptRoot "isle_lib.ps1")
$script:Rng = New-Object System.Random 33
$base = Join-Path $PSScriptRoot "Meadows_3.json" # (the 2.4 draft: it stays as it is, for the islets already in a world)
$docks = 0
foreach ($line in [IO.File]::ReadAllLines((Resolve-Path $base))) {
    $l = $line.Trim().TrimEnd(",")
    if (-not $l.StartsWith('{"kind"')) { continue }
    if ($l.Contains('"prefab": "DOCK"')) { continue }                       # the three stubs: the jetty below
    if ($l.Contains('"prefab": "barrell"')) { $l = $l -replace '"aboveGround": [0-9.]+', '"aboveGround": 0.5' } # (its middle is its origin: they stood sunk)
    $script:Lines.Add($l)
}

# ---- the jetty, on the villages' side
for ($i = 0; $i -lt 8; $i++) { Fixed "wood_floor" 8 (41 + 2 * $i) 0 -Sea 1.1 }
foreach ($x in 6, 10) { foreach ($z in 53, 55) { Fixed "wood_floor" $x $z 0 -Sea 1.1 } }
foreach ($p in @(@(7.05, 45), @(8.95, 45), @(7.05, 49), @(8.95, 49), @(5.05, 52.1), @(10.95, 52.1), @(5.05, 55.9), @(10.95, 55.9))) { Fixed "wood_pole2" $p[0] $p[1] 0 -Sea 0.1; Fixed "wood_pole2" $p[0] $p[1] 0 -Sea -1.9 }
Fixed "wood_pole2" 5.05 55.9 0 -Sea 1.5
Fixed "wood_pole2" 10.95 55.9 0 -Sea 1.5
Fixed "barrell" 5.8 52.8 0 -Sea 1.66
Fixed "barrell" 6.6 52.6 40 -Sea 1.66
Fixed "CargoCrate" 10.3 53.0 20 -Sea 1.1
Fixed "IoV_Prop_RopeCoil" 10.2 55.2 0 -Sea 1.1
Fixed "IoV_Prop_FishRack" 2.6 38.4 100
Fixed "IoV_Prop_FishNet" 12.4 39.6 20
Fixed "IoV_Prop_Rowboat" -1.6 43.2 140

# ---- the guards' camp on the west beach
Worn -35 -9 2.8
Put "fire_pit_haldor" -35 -9 0
Fixed "piece_logbench01" -35.4 -11.4 0
Fixed "piece_logbench01" -32.6 -8.4 95
Fixed "bone_stack" -36.8 -6.8 40 -0.05
Fixed "skull_pile" -33.2 -11.2 120 -0.05
Fixed "prop_wood_stack" -31.4 -11.6 40
foreach ($s in @(@(-38.6, -11.6, 70), @(-39.6, -9.0, 95), @(-38.8, -6.4, 120))) { Fixed "piece_sharpstakes" $s[0] $s[1] $s[2] }
Put "IoV_Spawner_Greydwarf" -34 -7.2 0 0.3
Put "IoV_Spawner_Greydwarf" -36.6 -9.6 0 0.3
Put "IoV_Spawner_Greydwarf_Shaman" -33.6 -10.0 0 0.3

# ---- the yards
Fixed "prop_wood_stack" 7.6 15.2 80
Fixed "Beech_Stub" 9.2 17.0 0 -0.25 -Size 0.55
Fixed "bucket" 5.6 20.8 0
Fixed "wood_fence" 23.8 19.6 40
Fixed "wood_fence" 25.8 21.6 50
Fixed "CargoCrate" 16.0 26.2 30 -0.06
Fixed "piece_bench01" 15.6 19.6 220

# ---- the shores
Cluster -60.0 -3.0 "Rock_3" 1.4 4 "Bush01"
Cluster -55.0 -22.0 "Rock_3" 1.6 5
Cluster -42.0 -42.0 "Rock_3" 1.4 4 "Bush01"
Cluster -53.0 20.0 "Rock_3" 1.3 4 "Bush01"
Cluster 55.0 14.0 "Rock_3" 1.5 4
Cluster 58.0 -12.0 "Rock_3" 1.4 4 "Bush01"
Cluster 4.0 -57.0 "Rock_3" 1.5 4
Cluster -36.0 42.0 "Rock_3" 1.2 3 "Bush01"
Put "FirTree_log_half" -56.0 8.0 60 0.2 -Tilt @(0, 90)
Fixed "shipwreck_karve_sternpost" -60.5 7.0 200 -0.9 -Tilt @(0, 12)

Save "Meadows_3_v3" "make_meadows_3_v3.ps1 (the 2.4 draft with 3.0.0's changes)"
