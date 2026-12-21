# Isle_Meadows_4: the ruin and its guards. A broken watch tower on a crag at the west end; the only easy way up is from the
# bay in the east, through the guards' camp and the fallen gate. A second chest lies hidden behind the crag.
. (Join-Path $PSScriptRoot "isle_lib.ps1")
$script:Rng = New-Object System.Random 404

# ---- land
Shape 24 9 2.3 1.2 0.95 180 0
Hill -6 0 22 4.6
Ridge -4 -12 -14 6 8 1.6
Level -6 0 6.4 8 7.4
Level 11 -4 3.4 4 2.7
Level -2.6 -15.6 1.5 1.8 2.0
Core -6 0 9.5

# ---- the tower, its look fixed; what fell off it lies about
Heart "StoneTowerRuins08" -6 0 0 0 101
Worn -6 0 4.8
Put "IoV_HallChest_Meadows" -4.5 1.6 40 0.46
Fixed "stone_wall_ruin" -1.2 6.4 35 -0.5 -Tilt @(0, 6)
Fixed "stone_wall_ruin_2" -12.4 -6.6 140 -1.4 -Tilt @(8, 0)
Fixed "stone_wall_2x1_ruin" 0.4 -6.0 70 -0.25 -Tilt @(0, 14)
Fixed "stone_wall_2x1_ruin" -9.6 7.6 200 -0.3 -Tilt @(10, 4)
foreach ($s in @(@(-0.6, -3.6), @(1.8, -7.4), @(-2.2, 7.6), @(0.4, 8.6), @(-13.6, 3.0), @(3.6, 6.2), @(5.4, -7.6), @(-4.0, -7.4))) { Fixed "stone_wall_1x1_ruin" $s[0] $s[1] (Rand 0 360) (-0.35) -Tilt @((Rand -35 35), (Rand -35 35)) }
Fixed "stone_pile" -1.6 4.4 40 -0.1
Fixed "stone_pile" -10.8 -4.4 130 -0.1
Fixed "barrell" -3.2 3.4 0 0.5
Fixed "barrell" -2.6 -3.9 30 0.35 -Tilt @(90, 0)

# ---- the gate: two pillars, one broken; the way through it
Fixed "stone_pillar" 4.4 2.0 0 -0.3
Fixed "stone_pillar" 4.4 2.0 0 1.7
Fixed "stone_wall_1x1_ruin" 4.4 2.0 30 3.2
Fixed "stone_pillar" 4.6 -2.0 10 -0.3
Fixed "stone_pillar" 6.2 -3.2 25 0.1 -Tilt @(0, 84)
Fixed "stone_wall_2x1_ruin" 4.1 3.9 90 -0.4
Fixed "stone_wall_2x1_ruin" 4.3 -4.0 85 -0.4
Path @(22, 0, 16.5, 0.6, 11.5, -0.8, 7.5, 0.2, 4.4, 0, -1.2, 0) 1.0
Put "piece_groundtorch_wood" 5.6 2.9 0 -Fuel 6
Put "piece_groundtorch_wood" 15.4 2.2 0 -Fuel 6

# ---- the guards' camp by the way
Worn 11 -4 2.8
Put "fire_pit_haldor" 11 -4.2 0
Fixed "piece_logbench01" 11.2 -6.4 5
Fixed "piece_logbench01" 8.8 -4.6 95
Fixed "bone_stack" 12.9 -5.8 40 -0.05
Fixed "bone_stack" 9.4 -6.6 150 -0.05
Fixed "skull_pile" 13.4 -3.2 220 -0.05
Fixed "prop_wood_stack" 8.4 -8.0 40
foreach ($s in @(@(15.4, -5.8, 100), @(14.6, -8.0, 130), @(12.4, -9.4, 165))) { Fixed "piece_sharpstakes" $s[0] $s[1] $s[2] }
Put "IoV_Spawner_Greydwarf" 10.2 -2.8 0 0.3
Put "IoV_Spawner_Greydwarf" 12.6 -4.4 0 0.3
Put "IoV_Spawner_Greydwarf_Shaman" 6.6 -1.4 0 0.3
Put "IoV_Spawner_Greydwarf_Elite_Leader" 0.6 0.4 0 0.3
Put "IoV_Spawner_Greydwarf" -8.4 9.4 0 0.3

# ---- the crag: rock breaking out of the tower's side and lying at its foot
Fixed "rock4_coast" -19.5 -7.5 30 -4.6 -Size 0.44
Fixed "rock4_coast" -20.5 5.5 210 -4.8 -Size 0.42
Fixed "rock4_coast" -9.5 -16.5 100 -4.4 -Size 0.36
Fixed "highstone" -14.6 -0.8 80 -2.6 -Tilt @(6, 8)
Fixed "highstone_2" -11.8 5.4 20 -3.0 -Tilt @(-8, 5)
Fixed "Rock_7_meadows" -13.4 -3.8 60 -0.9 -Tilt @(8, 4)
Crag @(@(-16.5, -1.5, 3.4), @(-18.6, 1.6, 2.6), @(-17.6, -5.4, 2.9), @(-14.8, -8.4, 2.4), @(-20.8, -2.8, 3.1), @(-16.2, 6.0, 2.8), @(-19.4, 8.6, 2.2), @(-21.8, 3.6, 2.3), @(-12.2, -12.4, 2.7), @(-8.0, -13.6, 2.2), @(-23.4, -6.4, 2.2), @(-22.6, 7.4, 2.0), @(-19.8, -9.6, 2.4), @(-15.6, -12.6, 1.9))
Cluster -26.0 -1.0 "Rock_3" 1.5 4
Cluster -23.0 11.0 "Rock_3" 1.2 3
Cluster -14.0 -19.0 "Rock_3" 1.3 4

# ---- the hidden chest: on the north foot of the crag, under a leaning slab, seen only from the water or from behind
Put "IoV_SeaChest_Meadows" -2.6 -15.6 350
Fixed "highstone" -4.9 -15.2 70 -1.6 -Tilt @(0, -22)
Fixed "Rock_3" -0.4 -15.0 120 -0.5 -Size 1.3
Fixed "Rock_3" -2.8 -13.2 40 -0.4 -Size 1.2
Put "IoV_Bush01" 1.2 -16.2 30

# ---- the bay: a broken landing, a boat's boards, driftwood; the rune stone in the birches
for ($i = 0; $i -lt 3; $i++) { Fixed "wood_floor" (21.5 + 2 * $i) 0 90 -Sea 1.0 }
foreach ($x in 22.6, 26.4) { foreach ($z in -0.95, 0.95) { Fixed "wood_pole2" $x $z 0 -Sea 0.0; Fixed "wood_pole2" $x $z 0 -Sea -2 } }
Fixed "wood_pole2" 29.6 -0.9 0 -Sea 0.2 -Tilt @(6, 4)
Fixed "wood_pole2" 29.6 -0.9 0 -Sea -1.8 -Tilt @(6, 4)
Fixed "wood_pole2" 29.9 1.0 0 -Sea -0.6 -Tilt @(-7, 3)
Fixed "shipwreck_karve_bottomboards" 20.4 7.6 60 -0.1 -Tilt @(4, 6)
Fixed "shipwreck_karve_sternpost" 23.2 9.0 200 -0.9 -Tilt @(0, 14)
Put "RuneStone_Meadows" 9.0 9.8 215
Worn 8.2 8.8 1.8
Path @(11.5, -0.8, 10.2, 4.6, 8.4, 8.4) 0.7
Put "IoV_FishingGround_Meadows" 32 9 0
Put "IoV_Spawner_Gull" -20 2 0 1

# ---- green: birches low on both sides, so the tower stays the highest thing; dead firs by it
Put "IoV_Birch1" 5.4 13.2 40 -0.1 -Size 0.7
Put "IoV_Birch2" 11.6 12.6 200 -0.1 -Size 0.62
Put "IoV_Birch1" 6.6 -13.6 120 -0.1 -Size 0.66
Put "IoV_FirTree_small_dead" -1.4 10.8 60 -0.1
Put "IoV_FirTree_small_dead" -15.4 -8.4 200 -0.1 -Size 0.8
foreach ($b in @(@(14.6, 9.4), @(2.0, 14.8), @(8.8, 13.8), @(10.6, -12.2), @(2.6, -11.8), @(17.4, 6.6), @(-6.6, 13.8))) { Put $(if ((Rand 0 1) -lt 0.5) { "IoV_Beech_small1" } else { "IoV_Beech_small2" }) $b[0] $b[1] (Rand 0 360) -0.05 }
foreach ($b in @(@(7.4, 4.6), @(12.8, 6.4), @(1.4, 11.2), @(-11.0, 11.4), @(16.6, -10.2), @(4.8, -10.4), @(19.0, 4.4), @(-3.4, 9.4), @(-9.2, -9.2))) { Put "IoV_Bush01" $b[0] $b[1] (Rand 0 360) }
Put "FirTree_log_half" 14.8 -11.6 30 0.2 -Tilt @(0, 90)
Cluster 21.0 -9.0 "Rock_3" 1.2 4 "IoV_Bush01"
Cluster 14.5 15.6 "Rock_3" 1.1 3
Cluster 11.0 -17.0 "Rock_3" 1.3 3
Cluster -4.0 18.0 "Rock_3" 1.3 4 "IoV_Bush01"
Cluster 24.0 5.0 "Rock_3" 0.8 2
foreach ($p in @(@("Flint", 22.4, -4.4), @("Flint", 19.6, 10.4), @("Stone", 17.8, -11.8), @("Branch", 9.4, 5.4), @("Branch", 17.0, -3.6), @("Mushroom", 6.2, 11.4), @("Mushroom", 10.4, 11.0), @("Dandelion", 13.8, 3.6))) { Put ("IoV_Pickable_" + $p[0]) $p[1] $p[2] (Rand 0 360) -Kind "pickable" }

Save "Isle_Meadows_4" "make_isle_meadows_4.ps1 (the ruin and its guards)"
