# Isle_Meadows_4: the ruin and its guards. Small on purpose (12-22, the user: "the land is big, what stands on it can't carry
# it"): a broken watch tower that fills its crag, a court before its door where the guards keep their fire, a fallen gate, and
# a short climb down to the bay in the east. A second chest is hidden under the crag.
. (Join-Path $PSScriptRoot "isle_lib.ps1")
$script:Rng = New-Object System.Random 404

# ---- land: the crag's top is the tower and its court, nothing more; round it the sea
Shape 15 6 2.0 1.22 1.0 180 0
Level -4 0 5.8 5 5.4
Level 3.0 0 6.2 3.4 5.4
Level 9.6 0 1.5 1.5 4.5
Level 11.6 0 1.5 1.5 3.5
Level 13.6 0 1.5 1.5 2.5
Level 15.6 0 1.5 1.5 1.5
Level -2.2 -11.6 1.5 1.6 1.3
Core -4 0 7

# ---- the tower, its look fixed; its hall chest on the ground floor, its face to who comes in
Heart "StoneTowerRuins08" -4 0 0 0 101
Worn -4 0 4.6
Put "IoV_HallChest_Meadows" -2.5 1.6 223 0.46

# ---- the court: the guards' fire, a log to sit on, bones; what is left of the wall round it
Worn 3.6 0 3.4
Real "fire_pit" 4.2 -1.6 0 -0.05 -Fuel 10
Real "piece_logbench01" 3.6 -3.6 5 -Fit 0.9
Real "bone_stack" 1.4 -3.4 40 -Fit 0.4
foreach ($w in @(@(2.4, 5.0, 8), @(4.6, 4.6, 22), @(2.2, -5.2, 172), @(4.6, -4.9, 158))) { Fixed "stone_wall_2x1_ruin" $w[0] $w[1] $w[2] -0.3 }




# ---- the gate at the court's edge, stakes outside it (the game's own: they break, and they hurt)
foreach ($z in 1.9, -1.9) { Fixed "stone_pillar" 6.9 $z 0 -0.4 }
Fixed "stone_pillar" 6.9 1.9 0 1.6
# the old stair up from the bay
for ($i = 0; $i -lt 4; $i++) { Fixed "stone_stair" (8.8 + 2 * $i) 0 90 -Sea (3.9 - $i) }
Real "piece_groundtorch_wood" 6.3 2.2 0 -Fuel 6
Real "piece_groundtorch_wood" 6.3 -2.2 0 -Fuel 6
Real "piece_sharpstakes" 5.6 3.8 270 -0.1
Real "piece_sharpstakes" 5.6 -3.8 270 -0.1
Path @(19, 0, 7.2, 0, 4, 0, 0, 0) 1.0

Put "IoV_Spawner_Greydwarf" 4.6 1.6 0 0.3
Put "IoV_Spawner_Greydwarf" 5.6 -1.4 0 0.3
Put "IoV_Spawner_Greydwarf_Shaman" 2.8 -2.2 0 0.3
Put "IoV_Spawner_Greydwarf_Elite_Leader" 1.8 0.6 0 0.3

# ---- the crag: broken rock all round the tower's back and sides, down to the water
Crag @(@(-11.4, -0.6, 3.0), @(-11.0, 3.6, 2.6), @(-10.6, -4.6, 2.7), @(-13.6, 1.6, 2.6), @(-13.0, -3.0, 2.5), @(-7.6, 8.0, 2.5), @(-3.4, 9.4, 2.2), @(-10.0, 6.8, 2.1), @(-7.4, -8.4, 2.4), @(-15.4, -0.6, 2.1), @(0.6, 10.6, 1.9), @(-11.4, -7.4, 2.0), @(-6.0, 11.0, 1.8))
Cluster -16.4 4.0 "Rock_3" 1.0 3
Cluster -9.0 -11.8 "Rock_3" 1.0 3

# ---- the hidden chest: in a hollow at the crag's north foot, seen from the water only
Put "IoV_SeaChest_Meadows" -2.2 -11.6 180
Fixed "Rock_3" -4.4 -11.2 70 -0.6 -Size 1.6
Fixed "Rock_3" 0.0 -11.2 200 -0.6 -Size 1.4
Fixed "Rock_3" -2.4 -9.4 40 -0.6 -Size 1.7

# ---- the bay: a short landing, the rune stone by the way up
for ($i = 0; $i -lt 3; $i++) { Fixed "wood_floor" (18.0 + 2 * $i) 0 90 -Sea 1.0 }
foreach ($x in 19.6, 22.8) { foreach ($z in -0.95, 0.95) { Fixed "wood_pole2" $x $z 0 -Sea 0.0; Fixed "wood_pole2" $x $z 0 -Sea -2 } }
Put "RuneStone_Meadows" 11.4 5.4 235
Worn 12.0 4.6 1.3
Put "IoV_FishingGround_Meadows" 25 9 0
Put "IoV_Spawner_Gull" -14 6 0 1

# ---- green
Put "IoV_Birch1" 9.4 8.0 40 -0.1 -Size 0.62
Put "IoV_Birch2" 9.0 -8.4 120 -0.1 -Size 0.6
Put "IoV_FirTree_small_dead" 0.4 -8.4 60 -0.1 -Size 0.8
foreach ($b in @(@(12.6, 7.6), @(6.0, 8.6), @(11.8, -6.4), @(5.6, -8.8))) { Put $(if ((Rand 0 1) -lt 0.5) { "IoV_Beech_small1" } else { "IoV_Beech_small2" }) $b[0] $b[1] (Rand 0 360) -0.05 }
foreach ($b in @(@(12.8, -3.6), @(7.4, 6.2), @(3.4, 8.0), @(14.4, 3.4), @(7.0, -7.0))) { Put "IoV_Bush01" $b[0] $b[1] (Rand 0 360) }
Cluster 14.0 -7.6 "Rock_3" 1.1 4
Cluster 13.6 9.4 "Rock_3" 1.0 3
Cluster 3.6 -13.0 "Rock_3" 1.0 3
foreach ($p in @(@("Flint", 15.6, -3.4), @("Flint", 15.0, 5.4), @("Branch", 10.8, -5.0), @("Mushroom", 8.4, 7.0), @("Dandelion", 12.4, 2.4))) { Put ("IoV_Pickable_" + $p[0]) $p[1] $p[2] (Rand 0 360) -Kind "pickable" }

Save "Isle_Meadows_4" "make_isle_meadows_4.ps1 (the ruin and its guards)"