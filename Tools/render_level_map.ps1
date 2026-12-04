param([string]$DataFile)
# Renders a side-view ASCII map. 1 column = 2 units, 1 row = 1 unit.
$lines = Get-Content $DataFile
$out = New-Object System.Collections.Generic.List[string]
$section = $null
function Flush($s) {
  if ($null -eq $s -or $s.skip) { return }
  $cols = [int][math]::Ceiling(($s.x1 - $s.x0) / 2)
  $rows = $s.ytop - $s.ybot + 1
  $grid = @(); for ($r = 0; $r -lt $rows; $r++) { $grid += ,([char[]](' ' * $cols)) }
  function Put($x, $y, $ch) {
    $c = [int][math]::Floor(($x - $s.x0) / 2); $r = $s.ytop - [int]$y
    if ($c -ge 0 -and $c -lt $cols -and $r -ge 0 -and $r -lt $rows) { $grid[$r][$c] = $ch }
  }
  function Span($x1, $x2, $y, $ch) { for ($x = $x1; $x -lt $x2; $x += 2) { Put $x $y $ch } }
  foreach ($e in $s.items) {
    $t = $e[0]; $a = $e[1..($e.Length-1)] | ForEach-Object { $d = 0.0; if ([double]::TryParse($_, [ref]$d)) { $d } else { 0.0 } }
    switch -CaseSensitive ($t) {
      'E' { Span $a[0] $a[1] $a[2] '='; for ($y = $a[2]-1; $y -ge $s.ybot; $y--) { Span $a[0] $a[1] $y '#' } }
      'T' { Span $a[0] $a[1] $a[2] '='; for ($y = $a[2]-1; $y -ge $a[3]; $y--) { Span $a[0] $a[1] $y '#' } }  # block with a bottom
      'L' { Span $a[0] $a[1] $a[2] '=' }
      'W' { for ($y = $a[2]; $y -le $a[3]; $y++) { Span $a[0] $a[1] $y '#' } }
      'F' { Span $a[0] $a[1] $a[2] '~' }
      'K' { Span $a[0] $a[1] $a[2] '^' }
      'M' { Span $a[0] $a[1] $a[2] '-'; Span $a[0] ($a[0]+4) $a[2] '>' }
      'V' { for ($y = $a[2]; $y -le $a[3]; $y++) { Put $a[0] $y '|' }; Put $a[0] $a[2] '>'; Put ($a[0]+2) $a[2] '>' }
      'R' { Span $a[0] $a[1] $a[2] '-'; Put $a[0] $a[2] '@' }
      'C' { for ($y = $a[2]; $y -le $a[3]; $y++) { Span $a[0] $a[1] $y 'C' } }
      '%' { for ($y = $a[2]; $y -le $a[3]; $y++) { Span $a[0] $a[1] $y '%' } }
      'LANT' { for ($x = $a[0]; $x -lt $a[1]; $x += 4) { Put $x $a[2] 'L' } }   # lantern row: x1 x2 y
      'SWING' { Put $a[0] $a[1] '+'; for ($y = $a[1]-1; $y -gt $a[1]-$a[2]; $y--) { Put $a[0] $y ':' }; Put ($a[0]-2) ($a[1]-$a[2]) 'J'; Put $a[0] ($a[1]-$a[2]) 'J'; Put ($a[0]+2) ($a[1]-$a[2]) 'J' }  # swinging log: pivot, rope, log
      'HINT' { Put $e[1] $e[2] 'H' }                                       # tutorial hint text
      'FADE' { for ($y = $a[2]; $y -le $a[3]; $y++) { for ($x = $a[0]; $x -lt $a[1]; $x += 2) { $c = [int][math]::Floor(($x - $s.x0) / 2); $r = $s.ytop - [int]$y; if ($c -ge 0 -and $c -lt $cols -and $r -ge 0 -and $r -lt $rows -and $grid[$r][$c] -eq ' ') { $grid[$r][$c] = 'f' } } } }  # foreground fade room (drawn behind objects)
      'GLINT' { Put $a[0] $a[1] 'g' }                                       # faint gold flicker (clue)
      'BLADE' {                                                             # patrol blade: range x1..x2 on the floor at y; start = 0..1 along the range
        for ($x = $a[0]; $x -lt $a[1]; $x += 2) { $c = [int][math]::Floor(($x - $s.x0) / 2); $r = $s.ytop - [int]$a[2]; if ($c -ge 0 -and $c -lt $cols -and $r -ge 0 -and $r -lt $rows -and $grid[$r][$c] -eq ' ') { $grid[$r][$c] = '-' } }
        $st = 0.0; if ($a.Length -gt 3) { $st = $a[3] }
        $bx = $a[0] + $st * ($a[1] - $a[0])
        if ($st -lt 0.5) { Put $bx $a[2] 'B'; Put ($bx + 2) $a[2] '>' } else { Put ($bx - 2) $a[2] '<'; Put $bx $a[2] 'B' }
      }
      'CAGE' { Put $a[0] $a[1] 'K' }                                        # light-spirit cage
      'EYES' { Put $a[0] $a[1] 'E'; Put ($a[0] + 2) $a[1] 'E' }             # Rahu's eyes open in the far background
      'HAND' {                                                              # Rahu's hand rises at x1 and chases to x2 (drawn in empty space only)
        for ($x = $a[0]; $x -lt $a[1]; $x += 2) {
          $c = [int][math]::Floor(($x - $s.x0) / 2); $r = $s.ytop - [int]$a[2]
          if ($c -ge 0 -and $c -lt $cols -and $grid[$r][$c] -eq ' ') { $grid[$r][$c] = '.' }
        }
        Put $a[0] $a[2] 'R'
      }
      default { Put $a[0] $a[1] $t }
    }
  }
  $out.Add(''); $out.Add($s.title)
  for ($r = 0; $r -lt $rows; $r++) { $out.Add(('{0,4} ' -f ($s.ytop - $r)) + (-join $grid[$r])) }
  $ruler = [char[]](' ' * $cols); $labels = [char[]](' ' * ($cols + 6))
  for ($x = [math]::Ceiling($s.x0 / 10) * 10; $x -lt $s.x1; $x += 10) {
    $c = [int][math]::Floor(($x - $s.x0) / 2); $ruler[$c] = '|'
    $txt = "$x"; for ($i = 0; $i -lt $txt.Length; $i++) { if ($c + $i -lt $labels.Length) { $labels[$c + $i] = $txt[$i] } }
  }
  $out.Add('   x ' + (-join $ruler)); $out.Add('     ' + (-join $labels))
}
$dx = 0.0
# Which parameters of each element are X coordinates (shifted by OFFSET).
$xParams = @{ 'E'=@(0,1); 'T'=@(0,1); 'L'=@(0,1); 'W'=@(0,1); 'F'=@(0,1); 'K'=@(0,1); 'M'=@(0,1); 'V'=@(0); 'R'=@(0,1); 'C'=@(0,1); '%'=@(0,1); 'LANT'=@(0,1); 'HAND'=@(0,1); 'BLADE'=@(0,1); 'FADE'=@(0,1) }
$only = $env:MAP_SECTIONS  # e.g. "2,3,4" to render some sections
$index = 0
foreach ($line in $lines) {
  $l = $line.Trim(); if ($l -eq '' -or $l.StartsWith('//')) { continue }
  if ($l.StartsWith('OFFSET')) { $dx = [double]($l -split '\s+')[1]; continue }
  if ($l.StartsWith('SECTION')) {
    Flush $section
    $index++
    $p = $l.Split('|'); $n = $p[1].Trim().Split(' ')
    $section = @{ title = $p[2].Trim(); x0 = [double]$n[0] + $dx; x1 = [double]$n[1] + $dx; ybot = [int]$n[2]; ytop = [int]$n[3]; items = New-Object System.Collections.Generic.List[object] }
    if ($only -and -not (($only -split ',') -contains "$index")) { $section = @{ title=''; x0=0; x1=0; ybot=0; ytop=-1; items = New-Object System.Collections.Generic.List[object]; skip=$true } }
    continue
  }
  $parts = $l -split '\s+'
  $px = $xParams[$parts[0]]; if ($null -eq $px) { $px = @(0) }
  foreach ($i in $px) { if ($parts.Length -gt $i + 1) { $parts[$i + 1] = [string]([double]$parts[$i + 1] + $dx) } }
  $section.items.Add($parts)
}
Flush $section
$out | ForEach-Object { $_ }
