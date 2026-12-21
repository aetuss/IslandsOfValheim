# For the isles' draft makers (make_isle_*.ps1, dot-sourced): one line a thing, written as iov_capture writes them.
# Numbers always with a point (the Turkish locale's comma once turned every turn to 0: the drafts of 2026-12-21).
$ErrorActionPreference = "Stop"
$script:Lines = New-Object System.Collections.Generic.List[string]
$script:Rng = New-Object System.Random 1

function N([double]$v) { return [Math]::Round($v, 4).ToString("0.####", [Globalization.CultureInfo]::InvariantCulture) }

# Unity's Euler turn (z, then x, then y) as a quaternion.
function Turn([double]$x, [double]$y, [double]$z) {
    $k = [Math]::PI / 360.0
    $cx = [Math]::Cos($x * $k); $sx = [Math]::Sin($x * $k); $cy = [Math]::Cos($y * $k); $sy = [Math]::Sin($y * $k); $cz = [Math]::Cos($z * $k); $sz = [Math]::Sin($z * $k)
    return @(($cy * $sx * $cz + $sy * $cx * $sz), ($sy * $cx * $cz - $cy * $sx * $sz), ($cy * $cx * $sz - $sy * $sx * $cz), ($cy * $cx * $cz + $sy * $sx * $sz))
}

# A thing. -Kind static: never networked (nothing to break or sync); prop/piece/pickable: the game's own object.
# -Above over the ground there; -Sea over the sea instead. -Tilt x, z degrees. -Size its scale (one number or x, y, z).
function Put([string]$Prefab, [double]$X, [double]$Z, [double]$Yaw = 0, [double]$Above = 0, [string]$Kind = "prop", $Sea = $null, [double[]]$Tilt = @(0, 0), $Size = $null, [double]$Chance = 1, [string]$Group = "", $Fuel = $null, $Seed = $null, [double]$Fit = 0) {
    $q = Turn $Tilt[0] $Yaw $Tilt[1]
    $s = '{"kind": "' + $Kind + '", "prefab": "' + $Prefab + '", "x": ' + (N $X) + ', "z": ' + (N $Z) + ', "yaw": ' + (N $Yaw) + ', "qx": ' + (N $q[0]) + ', "qy": ' + (N $q[1]) + ', "qz": ' + (N $q[2]) + ', "qw": ' + (N $q[3])
    if ($null -ne $Sea) { $s += ', "aboveSea": ' + (N $Sea) } else { $s += ', "aboveGround": ' + (N $Above) }
    if ($null -ne $Size) { $a = @($Size); if ($a.Count -eq 1) { $a = @($a[0], $a[0], $a[0]) }; $s += ', "sx": ' + (N $a[0]) + ', "sy": ' + (N $a[1]) + ', "sz": ' + (N $a[2]) }
    if ($Chance -lt 1) { $s += ', "chance": ' + (N $Chance) }
    if ($Group -ne "") { $s += ', "group": "' + $Group + '"' }
    if ($null -ne $Fuel) { $s += ', "fuel": ' + (N $Fuel) }
    if ($null -ne $Seed) { $s += ', "seed": ' + $Seed }
    if ($Fit -gt 0) { $s += ', "fit": ' + (N $Fit) }
    $script:Lines.Add($s + '}')
}
function Fixed([string]$Prefab, [double]$X, [double]$Z, [double]$Yaw = 0, [double]$Above = 0, $Sea = $null, [double[]]$Tilt = @(0, 0), $Size = $null) { Put $Prefab $X $Z $Yaw $Above "static" $Sea $Tilt $Size }
# The game's own thing, itself even in a core (it breaks, burns, hurts), laid on the ground as the ground lies.
function Real([string]$Prefab, [double]$X, [double]$Z, [double]$Yaw = 0, [double]$Above = 0, [double]$Fit = 0, $Fuel = $null) { Put $Prefab $X $Z $Yaw $Above "real" -Fuel $Fuel -Fit $Fit }
function Heart([string]$Location, [double]$X, [double]$Z, [double]$Yaw = 0, [double]$Above = 0, [int]$Seed = 0) { Put $Location $X $Z $Yaw $Above "vanilla" -Seed $Seed }
function Core([double]$X, [double]$Z, [double]$Radius) { $script:Lines.Add('{"kind": "marker", "prefab": "CORE", "x": ' + (N $X) + ', "z": ' + (N $Z) + ', "radius": ' + (N $Radius) + '}') }

# The land: its shape, then rises, ridges and level places on it.
function Shape([double]$Radius, [double]$Plateau, [double]$Height, [double]$Sx = 1, [double]$Sz = 1, [double]$Cliff = 0, $Cove = $null) {
    $s = '{"kind": "land", "prefab": "SHAPE", "radius": ' + (N $Radius) + ', "plateau": ' + (N $Plateau) + ', "height": ' + (N $Height) + ', "sx": ' + (N $Sx) + ', "sz": ' + (N $Sz) + ', "cliff": ' + (N $Cliff)
    if ($null -ne $Cove) { $s += ', "cove": ' + (N $Cove) }
    $script:Lines.Add($s + '}')
}
function Hill([double]$X, [double]$Z, [double]$Radius, [double]$High) { $script:Lines.Add('{"kind": "land", "prefab": "HILL", "x": ' + (N $X) + ', "z": ' + (N $Z) + ', "radius": ' + (N $Radius) + ', "aboveGround": ' + (N $High) + '}') }
function Ridge([double]$X, [double]$Z, [double]$X2, [double]$Z2, [double]$Radius, [double]$High) { $script:Lines.Add('{"kind": "land", "prefab": "RIDGE", "x": ' + (N $X) + ', "z": ' + (N $Z) + ', "x2": ' + (N $X2) + ', "z2": ' + (N $Z2) + ', "radius": ' + (N $Radius) + ', "aboveGround": ' + (N $High) + '}') }
function Level([double]$X, [double]$Z, [double]$Radius, [double]$Fade, [double]$Sea) { $script:Lines.Add('{"kind": "land", "prefab": "FLAT", "x": ' + (N $X) + ', "z": ' + (N $Z) + ', "radius": ' + (N $Radius) + ', "fade": ' + (N $Fade) + ', "aboveSea": ' + (N $Sea) + '}') }

# Worn ground: a spot, or a path through the points given (x, z pairs).
function Worn([double]$X, [double]$Z, [double]$Radius, [string]$Of = "dirt") { $script:Lines.Add('{"kind": "paint", "prefab": "' + $Of + '", "x": ' + (N $X) + ', "z": ' + (N $Z) + ', "radius": ' + (N $Radius) + '}') }
function Path([double[]]$Points, [double]$Radius = 0.9, [string]$Of = "dirt") {
    for ($i = 0; $i + 3 -lt $Points.Count; $i += 2) {
        $script:Lines.Add('{"kind": "paint", "prefab": "' + $Of + '", "x": ' + (N $Points[$i]) + ', "z": ' + (N $Points[$i + 1]) + ', "x2": ' + (N $Points[$i + 2]) + ', "z2": ' + (N $Points[$i + 3]) + ', "radius": ' + (N $Radius) + '}')
    }
}
function Rand([double]$From, [double]$To) { return $From + $script:Rng.NextDouble() * ($To - $From) }

# A handful of stones and bushes that lie together, as the sea and the wind leave them: one big, a few small by it.
function Cluster([double]$X, [double]$Z, [string]$Big = "Rock_3", [double]$Scale = 1, [int]$Small = 3, [string]$Bush = "") {
    Put $Big $X $Z (Rand 0 360) (-0.55 * $Scale) -Tilt @((Rand -12 12), (Rand -12 12)) -Size $Scale
    for ($i = 0; $i -lt $Small; $i++) {
        $a = Rand 0 6.283; $r = (Rand 1.1 2.1) * $Scale; $k = (Rand 0.3 0.65) * $Scale
        Put "Rock_4" ($X + [Math]::Cos($a) * $r) ($Z + [Math]::Sin($a) * $r) (Rand 0 360) (-0.4 * $k) -Tilt @((Rand -15 15), (Rand -15 15)) -Size $k
    }
    if ($Bush -ne "") { $a = Rand 0 6.283; Put $Bush ($X + [Math]::Cos($a) * 1.7 * $Scale) ($Z + [Math]::Sin($a) * 1.7 * $Scale) (Rand 0 360) }
}

# Broken rock standing out of a steep side: great mossy boulders sunk in it, one leaning on the next (x, z, size each).
function Crag([object[]]$Stones) {
    foreach ($s in $Stones) { Fixed "Rock_3" $s[0] $s[1] (Rand 0 360) (-0.95 * $s[2]) -Tilt @((Rand -22 22), (Rand -22 22)) -Size @(($s[2] * (Rand 0.85 1.2)), ($s[2] * (Rand 0.9 1.35)), ($s[2] * (Rand 0.85 1.2))) }
}

function Save([string]$Id, [string]$Tool) {
    $file = Join-Path $PSScriptRoot "$Id.json"
    $text = "{`n  `"name`": `"$Id`",`n  `"islet`": `"$Id`",`n  `"rev`": 1,`n  `"tool`": `"$Tool`",`n  `"count`": $($script:Lines.Count),`n  `"objects`": [`n    " + ($script:Lines -join ",`n    ") + "`n  ]`n}`n"
    [IO.File]::WriteAllText($file, $text, (New-Object Text.UTF8Encoding $false))
    "$Id`: $($script:Lines.Count) lines"
}
