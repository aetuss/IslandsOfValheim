# Isle_Meadows_3: the lighthouse isle. Long, low in the west (jetty, the keeper's yard), a rocky headland in the east with
# the lighthouse on it; a trodden path joins them. +x is the headland's end.
. (Join-Path $PSScriptRoot "isle_lib.ps1")
$script:Rng = New-Object System.Random 303

# ---- land
Shape 25 11 2.2 1.3 0.85 0 180
Hill 20 0 19 4.6
Hill 25 -9 9 2.2
Ridge 4 -13 8 11 7 2.2
Level 21 0 5.2 6 7.4
Level -10 5 4.6 3.5 2.3
Level -15.0 1.4 3.0 1.8 2.15
Core 21 0 9
Core -10 5 5.5
Core -26 -3 8

# ---- the lighthouse and its foot
Put "IoV_Lighthouse_Meadows" 21 0 -90
Worn 21 0 4.6
Worn 16.6 0 1.6 "paved"
Real "wood_stack" 19.4 4.9 107 -Fit 0.9
Real "piece_bench01" 17.5 3.0 310 -Fit 0.9
Put "piece_groundtorch_wood" 14.6 1.5 0 -Fuel 6
Put "piece_groundtorch_wood" 14.6 -1.6 0 -Fuel 6

# ---- the headland's rock: great stones standing out of its side and lying at its foot, not a smooth cone
Fixed "rock4_coast" 29.5 6.5 40 -5.2 -Size 0.42
Fixed "rock4_coast" 31.5 -5.5 200 -5.0 -Size 0.46
Fixed "rock4_coast" 22.5 -13.5 120 -4.6 -Size 0.40
Fixed "rock4_coast" 20.5 12.5 290 -4.4 -Size 0.36
Fixed "highstone" 28.6 1.2 75 -2.6 -Tilt @(8, 6)
Fixed "highstone_2" 27.0 -7.4 140 -2.8 -Tilt @(-6, 8)
Fixed "Rock_7_meadows" 24.6 6.4 130 -1.2 -Tilt @(-6, 8)
Fixed "widestone_2" 15.4 -9.0 60 -1.7
Fixed "rock4_coast" 27.5 -11.5 75 -3.4 -Size 0.3
Fixed "rock4_coast" 26.0 10.5 160 -3.2 -Size 0.28
Fixed "Rock_7_meadows" 25.6 4.2 20 -0.8 -Tilt @(6, 0)
Fixed "Rock_7_meadows" 26.3 -3.6 200 -0.9 -Tilt @(-8, 5)
Crag @(@(28.4, 4.8, 3.0), @(30.6, 1.0, 3.6), @(29.8, -3.6, 2.6), @(24.6, 9.2, 2.6), @(20.4, 9.8, 2.2), @(32.4, 4.0, 2.4), @(28.8, -8.4, 2.8), @(23.6, -9.8, 2.5), @(17.4, -11.8, 2.4), @(20.0, -13.8, 2.0), @(12.6, -10.6, 1.8))
Cluster 34.5 1.5 "Rock_3" 1.5 4
Cluster 30.0 11.5 "Rock_3" 1.2 3
Cluster 27.0 -16.5 "Rock_3" 1.4 4
Cluster 12.5 -13.5 "Rock_3" 1.1 3 "IoV_Bush01"
Cluster 13.0 13.0 "Rock_3" 1.0 3 "IoV_Bush01"

# ---- the path: jetty, yard, over the rise, lighthouse
Path @(-16.5, -3, -13.2, -1.6, -8.5, -1.8, -3, -2.6, 3, -1.2, 8, 0.8, 12.5, 0.6, 17, 0) 0.95
Path @(-13.2, -1.6, -13.4, 1.8) 0.9
Worn -12.6 1.2 2.4
Worn -15.0 1.2 2.0
Worn -10 5 4.0

# ---- the keeper's hut and yard
Heart "WoodHouse1" -10 5 200 0 11
Put "IoV_HallChest_Meadows" -9.45 6.5 200
Real "fire_pit" -15.0 1.0 0 -0.05 -Fuel 10
Real "piece_logbench01" -16.3 2.4 140 -Fit 1.0
Real "wood_stack" -5.2 3.3 110 -Fit 0.9
# berries behind a fence
Real "wood_fence" -5.2 9.6 90 -Fit 1.1
Real "wood_fence" -5.2 12.4 90 -Fit 1.1
Real "wood_fence" -6.8 13.9 0 -Fit 1.1
Real "wood_fence" -9.6 13.9 0 -Fit 1.1
Real "wood_fence" -10.9 12.6 78 -Fit 1.1
Put "IoV_RaspberryBush" -7.1 11.6 20
Put "IoV_RaspberryBush" -9.4 12.3 150
Put "IoV_RaspberryBush" -8.4 10.2 260
Put "piece_beehive" -3.6 6.2 250

# ---- the jetty: a walk of planks to a wider head where boats lie
for ($i = 0; $i -lt 7; $i++) { Fixed "wood_floor" (-17 - 2 * $i) -3 90 -Sea 1.1 }
Fixed "wood_floor" -29 -5 90 -Sea 1.1
Fixed "wood_floor" -31 -3 90 -Sea 1.1
Fixed "wood_floor" -31 -5 90 -Sea 1.1
foreach ($p in @(@(-20, -3.95), @(-20, -2.05), @(-24, -3.95), @(-24, -2.05), @(-28, -2.05), @(-28, -5.95), @(-31.9, -5.95), @(-31.9, -2.05))) {
    Fixed "wood_pole2" $p[0] $p[1] 0 -Sea 0.1
    Fixed "wood_pole2" $p[0] $p[1] 0 -Sea -1.9
}
Fixed "wood_pole2" -31.9 -4.0 0 -Sea 1.3
Fixed "wood_pole2" -31.9 -4.0 0 -Sea -0.7
Fixed "wood_pole2" -31.9 -4.0 0 -Sea -2.7
Fixed "wood_pole2" -28 -5.95 0 -Sea 1.5
Put "IoV_FishingGround_Meadows" -36 -10 0
Put "IoV_Spawner_Gull" 28 6 0 1
Put "IoV_Prop_Rowboat" -18.6 -9.0 215 -Fit 1.2

# ---- green: a stand of birches on the rise, bushes at its edge, the shore's stones
Put "IoV_Birch1" 3.5 7.6 40 -0.1
Put "IoV_Birch2" 7.4 9.2 200 -0.1
Put "IoV_Birch1" -0.4 10.6 120 -0.1
Put "IoV_Birch2" 0.6 -9.0 300 -0.1
Put "IoV_Birch1" 5.0 -10.8 15 -0.1
foreach ($b in @(@(5.6, 5.2), @(2.0, 9.8), @(9.6, 6.8), @(-2.6, 7.9), @(2.8, -7.2), @(-1.8, -11.4), @(7.6, -8.4))) { Put $(if ((Rand 0 1) -lt 0.5) { "IoV_Beech_small1" } else { "IoV_Beech_small2" }) $b[0] $b[1] (Rand 0 360) -0.05 }
foreach ($b in @(@(6.4, 3.6), @(-0.8, 5.4), @(10.8, 4.6), @(-3.6, -7.4), @(4.2, -5.6), @(9.8, -5.4), @(-15.6, 9.4), @(-20.4, 6.6))) { Put "IoV_Bush01" $b[0] $b[1] (Rand 0 360) }
Cluster -23.5 6.0 "Rock_3" 1.0 3
Cluster -14.5 -12.0 "Rock_3" 1.2 4 "IoV_Bush01"
Cluster -3.0 -17.0 "Rock_3" 1.3 3
Cluster -12.5 16.0 "Rock_3" 1.1 3
Cluster 2.0 17.2 "Rock_3" 1.3 4 "IoV_Bush01"
Cluster -27.5 1.6 "Rock_3" 0.8 2
foreach ($p in @(@("Pickable_Flint", -20.5, -7.4), @("Pickable_Flint", -22.0, 3.0), @("Pickable_Stone", -16.0, -14.6), @("Pickable_Branch", -13.4, -8.4), @("Pickable_Branch", 1.4, 12.6), @("Pickable_Dandelion", -2.2, 2.4), @("Pickable_Dandelion", -7.4, -5.2), @("Pickable_Mushroom", 4.4, 9.4), @("Pickable_Mushroom", 1.8, 8.2))) { Put ("IoV_" + $p[0]) $p[1] $p[2] (Rand 0 360) -Kind "pickable" }

Save "Isle_Meadows_3" "make_isle_meadows_3.ps1 (the lighthouse isle)"
