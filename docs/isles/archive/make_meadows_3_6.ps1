# Writes drafts\Isle_Meadows_3..6.json from the old small Meadows islets captured in the game (the live tour's
# "capture": drafts\Cap_Small_Meadows_1..3.json), 2026-12-20:
#   3, 4, 5: the old islets 1, 2, 3 as they were, their buildings in a core (unbreakable, static, nothing to sync);
#   6: the lighthouse isle: our lighthouse on the high ground, the old islet 1's hut as its keeper's, in ruins, beside it,
#      the hut's chest, two greydwarfs, the fishing ground.
# The dresser (live tour "dress") then adds plants and rocks round what is here and keeps all of it.
param([string]$Drafts = (Join-Path $PSScriptRoot "..\..\drafts"))
$inv = [Globalization.CultureInfo]::InvariantCulture
function F($v) { ([math]::Round([double]$v, 3)).ToString("0.###", $inv) }
function Rows($file) {
    Get-Content $file | Where-Object { $_.TrimStart().StartsWith('{"kind"') } | ForEach-Object {
        $l = $_.Trim().TrimEnd(',')
        $m = [regex]::Match($l, '"prefab": "([^"]+)".*?"x": (-?[\d.]+).*?"z": (-?[\d.]+)')
        [pscustomobject]@{ Line = $l; P = $m.Groups[1].Value; X = [double]::Parse($m.Groups[2].Value, $inv); Z = [double]::Parse($m.Groups[3].Value, $inv) }
    }
}
function Piece($p) { $p -match '^(wood_|stone_|darkwood_|piece_)' -and $p -ne 'wood_stepladder' -or $p -eq 'wood_stepladder' }
function Core([double]$x, [double]$z, [double]$r) { '{"kind": "marker", "prefab": "CORE", "x": ' + (F $x) + ', "y": 0, "z": ' + (F $z) + ', "yaw": 0, "qx": 0, "qy": 0, "qz": 0, "qw": 1, "aboveGround": 0, "radius": ' + (F $r) + '}' }
function Write-Draft($id, $lines) {
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append("{`n  ""name"": ""$id"",`n  ""islet"": ""$id"",`n  ""rev"": 1,`n  ""tool"": ""make_meadows_3_6.ps1 (from the old islets' capture)"",`n  ""count"": $($lines.Count),`n  ""objects"": [`n")
    for ($i = 0; $i -lt $lines.Count; $i++) { [void]$sb.Append("    " + $lines[$i]); [void]$sb.Append($(if ($i -lt $lines.Count - 1) { ",`n" } else { "`n" })) }
    [void]$sb.Append("  ]`n}`n")
    [IO.File]::WriteAllText((Join-Path $Drafts "$id.json"), $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
    "wrote $id ($($lines.Count) lines)"
}
# the main building's core: the pieces within 13 m of the middle, round their middle, out to the furthest and a bit
function Main-Core($rows) {
    $near = @($rows | Where-Object { (Piece $_.P) -and [math]::Sqrt($_.X * $_.X + $_.Z * $_.Z) -lt 13 })
    if ($near.Count -eq 0) { return $null }
    $cx = ($near | Measure-Object X -Average).Average; $cz = ($near | Measure-Object Z -Average).Average
    $r = ($near | ForEach-Object { [math]::Sqrt(($_.X - $cx) * ($_.X - $cx) + ($_.Z - $cz) * ($_.Z - $cz)) } | Measure-Object -Maximum).Maximum + 1.5
    [pscustomobject]@{ X = $cx; Z = $cz; R = [math]::Min($r, 12); Pieces = $near }
}

for ($k = 1; $k -le 3; $k++) {
    $rows = @(Rows (Join-Path $Drafts "Cap_Small_Meadows_$k.json"))
    $core = Main-Core $rows
    $lines = New-Object System.Collections.Generic.List[string]
    if ($core) { $lines.Add((Core $core.X $core.Z $core.R)) }
    foreach ($r in $rows) { $lines.Add($r.Line) }
    Write-Draft "Isle_Meadows_$($k + 2)" $lines
}

# 6: the lighthouse isle
$rows = @(Rows (Join-Path $Drafts "Cap_Small_Meadows_1.json"))
$hut = Main-Core $rows
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add((Core 0 1 5))
$q = [System.Numerics.Quaternion]::CreateFromYawPitchRoll(200 * [math]::PI / 180, 0, 0)
$lines.Add('{"kind": "prop", "prefab": "IoV_Lighthouse_Meadows", "x": 0, "y": 0, "z": 1, "yaw": 200, "qx": 0, "qy": ' + (F $q.Y) + ', "qz": 0, "qw": ' + (F $q.W) + ', "aboveGround": 0}')
# the keeper's hut: the old hut moved to 8 m south-east of the lighthouse, with its chest
$ox = 7.5 - $hut.X; $oz = -5.5 - $hut.Z
$lines.Add((Core 7.5 -5.5 ([math]::Min($hut.R, 7))))
function Moved($r) { $s = [regex]::Replace($r.Line, '"x": -?[\d.]+', ('"x": ' + (F ($r.X + $ox)))); [regex]::Replace($s, '"z": -?[\d.]+', ('"z": ' + (F ($r.Z + $oz)))) }
foreach ($r in $hut.Pieces) { $lines.Add([string](Moved $r)) }
foreach ($r in $rows | Where-Object { $_.P -match 'TreasureChest' }) { $lines.Add([string](Moved $r)) }
$lines.Add('{"kind": "prop", "prefab": "IoV_Spawner_Greydwarf", "x": -6, "y": 0, "z": -4, "yaw": 0, "qx": 0, "qy": 0, "qz": 0, "qw": 1, "aboveGround": 0}')
$lines.Add('{"kind": "prop", "prefab": "IoV_Spawner_Greydwarf", "x": 4, "y": 0, "z": 7, "yaw": 0, "qx": 0, "qy": 0, "qz": 0, "qw": 1, "aboveGround": 0}')
$lines.Add('{"kind": "prop", "prefab": "IoV_FishingGround_Meadows", "x": 0, "y": 0, "z": 0, "yaw": 0, "qx": 0, "qy": 0, "qz": 0, "qw": 1, "aboveGround": 0}')
Write-Draft "Isle_Meadows_6" $lines
