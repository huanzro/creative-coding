$ErrorActionPreference = 'Stop'
$sources = 'Journey.cs', 'JourneyChapters.cs', 'JourneyStars.cs', 'StarGuideDrawing.cs', 'JourneyForest.cs', 'ForestMaze.cs', 'JourneyMaze.cs', 'JourneyRuins.cs', 'JourneyRuinLoot.cs', 'JourneyRuinRetry.cs', 'RuinAtlas.cs', 'AtmosphereMotion.cs', 'ExhibitProtocol.cs', 'SpiritFrame.cs', 'OpeningTiming.cs', 'SpiritFlight.cs', 'FireflyCourse.cs' |
    ForEach-Object { Join-Path $PSScriptRoot "../Assets/Scripts/$_" }
Add-Type -Path $sources

function Assert($condition, $message) {
    if (!$condition) { throw $message }
}

function New-Maze($seed, $speed) {
    $journey = [Echoes.Journey]::new($seed)
    $journey.SelectChapter(0)
    $checkpoint = $journey.Checkpoint
    $checkpoint.forestBranch = 1
    $checkpoint.forestDepth = 112
    $checkpoint.forestLane = -1
    $checkpoint.forestSeed = $seed
    Assert ($journey.Restore($checkpoint)) 'The saved left approach loads.'
    $journey.MazeWalkScale = $speed
    $journey.SetHand([Echoes.Hand]::Open)
    for ($tick = 0; $tick -lt 300 -and !$journey.ForestMazeActive; $tick++) {
        $journey.Flight.Reset(.5, $journey.ForestHeightLimit)
        $journey.Step(.02, .3)
    }
    Assert ($journey.ForestMazeActive) 'The approach reaches the maze.'
    $journey.Flight.Reset(0)
    return $journey
}

function Get-SignedTurn($from, $to) { return (($to - $from + 540) % 360) - 180 }

function Get-ExitHeading($node, $exit) {
    return [Math]::Atan2($exit.X - $node.X, $exit.Z - $node.Z) * 180 / [Math]::PI
}

$slow = New-Maze 541 .65
$fast = New-Maze 541 2
for ($tick = 0; $tick -lt 100; $tick++) {
    $slow.Step(.02, .65)
    $fast.Step(.02, .65)
}
Assert ($slow.ForestMazeTravel -gt 2 -and $fast.ForestMazeTravel -gt 2 * $slow.ForestMazeTravel) 'The speed setting changes grounded travel at the same sound level.'
$fast.MazeWalkScale = 20
Assert ($fast.MazeWalkScale -eq [Echoes.Journey]::MaximumMazeWalkScale) 'The speed setting clamps the upper extreme.'
$fast.MazeWalkScale = -20
Assert ($fast.MazeWalkScale -eq [Echoes.Journey]::MinimumMazeWalkScale) 'The speed setting clamps the lower extreme.'
$fast.MazeWalkScale = [single]::NaN
Assert ($fast.MazeWalkScale -eq [Echoes.Journey]::MinimumMazeWalkScale) 'An invalid speed preserves the current setting.'

foreach ($button in 0..1) {
    $maze = New-Maze 541 1.30
    for ($tick=0; $tick -lt 850 -and $maze.MazeMotion -ne 'Choosing'; $tick++) { $maze.Step(.02, .45) }
    Assert ($maze.MazeMotion -eq 'Choosing') 'Reach the first fork with a grounded actor.'
    $atFork = $maze.ForestMazeTravel
    $room = $maze.ForestMaze.Nodes[$maze.ForestMazeNode]
    $passages = @($maze.ForestMaze.Connections($room.Id) | ForEach-Object { $_.Other($room.Id) } | Where-Object { $_ -ne $maze.ForestMaze.Entry })
    $exit = $maze.ForestMaze.Nodes[$passages[$button]]
    $degrees = Get-SignedTurn $maze.ForestMazeHeading (Get-ExitHeading $room $exit)
    $maze.SetHand([Echoes.Hand]::Fist)
    $maze.SetMazeSteering($degrees -lt 0, $degrees -gt 0)
    for ($tick=0; $tick -lt [Math]::Round([Math]::Abs($degrees)/2.24); $tick++) { $maze.Step(.02,0) }
    $maze.SetMazeSteering($false,$false)
    Assert ($maze.ForestMazeTarget -eq -1 -and $maze.ForestMazeTravel -eq $atFork) 'Aim in place without automatically choosing a tunnel.'
    $maze.SetHand([Echoes.Hand]::Open)
    $maze.Step(.02,0)
    Assert ($maze.ForestMazeTarget -eq $exit.Id) 'Walking from the stationary fork selects the nearest heading.'
    for ($tick=0; $tick -lt 390; $tick++) { $maze.Step(.02, 0) }
    Assert ($maze.ForestMazeTravel -gt $atFork + 7) 'The silent open hand keeps walking after the old four-meter doorway limit.'
    $maze.SetHand([Echoes.Hand]::Fist)
    for ($tick=0; $tick -lt 32; $tick++) { $maze.Step(.02, .65) }
    $stopped = $maze.ForestMazeTravel
    for ($tick=0; $tick -lt 32; $tick++) { $maze.Step(.02, .65) }
    Assert ($maze.ForestMazeTravel -eq $stopped) 'A fist keeps the character stopped even when there is sound.'
    $maze.SetHand([Echoes.Hand]::Open)
    $maze.Step(.10, 0)
    Assert ($maze.ForestMazeTravel -gt $stopped) 'Opening the hand resumes movement while the input is silent.'
    for ($tick=0; $tick -lt 3000 -and $maze.MazeMotion -ne 'Choosing'; $tick++) { $maze.Step(.02, 0) }
    Assert ($maze.MazeMotion -eq 'Choosing') 'The silent walk reaches the next branching room.'
    $nextFork = $maze.ForestMazeTravel
    $maze.SetHand([Echoes.Hand]::Fist)
    for ($tick=0; $tick -lt 125; $tick++) { $maze.Step(.02, .65) }
    Assert ($maze.ForestMazeTravel -eq $nextFork) 'Keeping the fist closed lets the player stay at the next junction.'
}

foreach ($side in 0..1) {
    $sign = 2 * $side - 1
    $positions = @()
    foreach ($hold in @(.20, .57)) {
        $trail = [Echoes.Journey]::new(541)
        $trail.SelectChapter(0)
        $trail.SetHand([Echoes.Hand]::Open)
        $trail.SetForestLateralInput($side -eq 0, $side -eq 1)
        for ($tick=0; $tick -lt [Math]::Round($hold * 100); $tick++) { $trail.Step(.01, 0) }
        $trail.SetForestLateralInput($false, $false)
        for ($tick=0; $tick -lt 250; $tick++) { $trail.Step(.02, 0) }
        $stopped = $trail.ForestLane
        for ($tick=0; $tick -lt 35; $tick++) { $trail.Step(.02, 0) }
        Assert ($trail.Distance -eq 0 -and $trail.ForestLane -eq $stopped) 'Released input settles at an actual horizontal position.'
        $positions += $sign * $stopped
    }
    Assert ($positions[0] -gt .12 -and $positions[0] -lt .28 -and $positions[1] -gt 2 * $positions[0] -and $positions[1] -lt .8) 'A longer hold moves farther. Both holds stop between the old lanes.'
}

$privateProperty = [System.Reflection.BindingFlags]'Instance,Public,NonPublic'
$distance = [Echoes.Journey].GetProperty('Distance', $privateProperty)
$lane = [Echoes.Journey].GetProperty('ForestLane', $privateProperty)
$forestX = [Echoes.Journey].GetMethod('ForestPositionX', $privateProperty)
function Get-ForkX($game) {
    if ($game.ForestMazeActive) { return $game.ForestMazeX }
    return $forestX.Invoke($game, [object[]]@([single]$game.ForestLane, [single]$game.Distance))
}

foreach ($side in 0..1) {
    $branch = if ($side -eq 0) { 'Left' } else { 'Right' }
    $sign = 2 * $side - 1
    $fork = [Echoes.Journey]::new(541)
    $fork.SelectChapter(0)
    $fork.SetHand([Echoes.Hand]::Open)
    $distance.SetValue($fork, [single]102.5)
    $buttonSent = $false
    $largestStep = 0
    for ($tick=0; $tick -lt 950 -and $fork.Distance -lt 124; $tick++) {
        if (!$buttonSent -and $fork.Distance -ge 111.45) {
            Assert ($fork.Touch($side)) 'A late press at the visible split is accepted.'
            $fork.SetForestLateralInput($side -eq 0, $side -eq 1)
            $buttonSent = $true
        }
        $beforeX = Get-ForkX $fork
        $beforeDepth = $fork.Distance
        $fork.Step(.02, .55)
        if ($fork.Branch -ne 'Shared') { $fork.SetForestLateralInput($false,$false) }
        $dx = (Get-ForkX $fork) - $beforeX
        $dz = $fork.Distance - $beforeDepth
        $largestStep = [Math]::Max($largestStep, [Math]::Sqrt($dx*$dx + $dz*$dz))
    }
    Assert ($buttonSent -and $fork.Branch -eq $branch -and $fork.Distance -ge 124) "The $branch route completes the continuous bend after a late input."
    Assert ($largestStep -lt .16) "The $branch route never teleports at the choice or entry."
    Assert (($sign * (Get-ForkX $fork)) -gt 10.5) "The $branch route lands on its own road after the bend."
    $save = $fork.Checkpoint
    Assert ($save.forestDepth -eq 112) "The $branch choice keeps the existing fork checkpoint."
    $save.forestLane = 0
    Assert ($fork.Restore($save) -and ($sign * (Get-ForkX $fork)) -gt 1) "The $branch checkpoint resumes outside the center divider."
}

foreach ($kind in @('Web','Maw')) {
    $circle = [Echoes.Journey]::new(541)
    $circle.SelectChapter(0)
    $circle.SetHand([Echoes.Hand]::Open)
    $trap = $circle.ForestFeatures | Where-Object Kind -eq $kind | Select-Object -First 1
    Assert ($trap.Lane -ne [Math]::Round($trap.Lane)) 'The trap is anchored between the old lane positions.'
    $lane.SetValue($circle,[single]($trap.Lane + .40))
    $distance.SetValue($circle,[single]($trap.Depth - .83))
    $circle.Flight.Reset($trap.Altitude)
    $circle.Step(.001,0)
    Assert (!$trap.Collected -and $circle.Phase -eq 'ForestExplore') 'A diagonal outside the circular reach stays safe.'
    $distance.SetValue($circle,[single]$trap.Depth)
    $circle.Flight.Reset($trap.Altitude)
    $circle.Step(.001,0)
    Assert ($trap.Collected -and $circle.Phase -eq 'ForestTrapped') 'The same off-center point is caught when it moves inside the physical circle.'

    foreach ($wide in @($false,$true)) {
        $trial=[Echoes.Journey]::new(541)
        $trial.SelectChapter(0)
        $trial.SetHand([Echoes.Hand]::Open)
        $trial.ForestWebRange=if ($kind -eq 'Web' -and $wide) { 1.65 } else { .45 }
        $trial.ForestMawRange=if ($kind -eq 'Maw' -and $wide) { 1.65 } else { .45 }
        $trap=$trial.ForestFeatures | Where-Object Kind -eq $kind | Select-Object -First 1
        $distance.SetValue($trial,[single]($trap.Depth-8))
        $trial.Flight.Reset(.42)
        $trial.Step(.02,0)
        Assert (!$trap.Collected -and $trial.ForestThreatPulse -eq 0) 'From a distance the full trap stays hidden.'

        $distance.SetValue($trial,[single]$trap.Depth)
        $trial.Flight.Reset(.46)
        $trial.Step(.02,0)
        Assert (!$trap.Collected -and $trial.ForestThreatPulse -eq 0 -and $trial.Phase -eq 'ForestExplore') 'Passing at a safe height never wakes a predator.'

        $distance.SetValue($trial,[single]($trap.Depth+.52))
        $lane.SetValue($trial,[single]($trap.Lane+.27))
        $trial.Flight.Reset($trap.Altitude)
        $trial.Step(.02,0)
        Assert ($trap.Collected -eq $wide -and ($trial.ForestThreatPulse -eq 1) -eq $wide -and
                ($trial.Phase -eq 'ForestTrapped') -eq $wide) 'A scare and a committed capture happen on the same tick, only within the configured range of that predator.'
        if ($wide) {
            $trial.Touch(0) | Out-Null
            $trial.SetHand([Echoes.Hand]::Fist)
            $trial.Step(.02,1)
            Assert ($trial.Phase -eq 'ForestTrapped' -and $trial.ForestThreatPulse -eq 1 -and
                    $trial.ForestTrap -eq $kind) 'Steering away after the scare cannot leave a harmless visible predator.'
        }
    }
}
foreach ($kind in @('Amber','Scarlet')) {
    $trial = [Echoes.Journey]::new(541)
    $trial.SelectChapter(0)
    $trial.SetHand([Echoes.Hand]::Open)
    $fly = $trial.ForestFeatures | Where-Object Kind -eq $kind | Select-Object -First 1
    $lane.SetValue($trial, [single]$fly.LaneAt($trial.Time))
    $distance.SetValue($trial, [single]($fly.DepthAt($trial.Time) - 1.10))
    $trial.Flight.Reset($fly.AltitudeAt($trial.Time))
    $trial.Step(.0001, 0)
    Assert (!$fly.Collected) "The default $kind range rejects a distant contact."
    $trial.ForestFireflyRange = 100
    Assert ($trial.ForestFireflyRange -eq 2) 'The firefly range clamps to its maximum.'
    $trial.Step(.0001, 0)
    Assert ($fly.Collected -and $trial.ForestContact -eq $fly) "Increasing the range applies to the same $kind firefly."
    $trial.ForestFireflyRange = -1
    Assert ($trial.ForestFireflyRange -eq .5) 'The firefly range clamps to its minimum.'
}

$debug = [Echoes.Journey]::new(541)
$debug.ForestFireflyRange = 1.7
foreach ($kind in @('Maw','Spider')) {
    $expected = if ($kind -eq 'Spider') { 'Web' } else { 'Maw' }
    Assert ($debug.JumpToForestDebugPoint([Echoes.ForestDebugPoint]$kind)) "Start the $kind debug point."
    Assert ($debug.Phase -eq 'ForestTrapped' -and $debug.ForestTrap -eq $expected -and $debug.Age -eq 0 -and
        $debug.ForestHasRescue -and $debug.ForestThreatPulse -gt 0) "The $kind breakpoint starts the real capture beat."
}
Assert ($debug.JumpToForestDebugPoint([Echoes.ForestDebugPoint]::MazeEnd) -and
    $debug.ForestMazeNode -eq $debug.ForestMaze.RootChamber -and $debug.ForestMazeFloor -eq 2 -and
    $debug.Phase -eq 'ForestPlanting' -and $debug.ForestPlantsRequired -eq 2) 'The maze debug point opens the two-root chamber.'
foreach ($index in 0..2) {
    $point = @('GearDoor','RecyclerDoor','PredictionDoor')[$index]
    Assert ($debug.JumpToForestDebugPoint([Echoes.ForestDebugPoint]$point) -and $debug.ForestDoor -eq $index -and
        $debug.Phase -eq 'ForestDoor' -and $debug.Age -eq 0 -and $debug.Cue -eq 'ForestDoor') "Start door $index at the first frame."
    $debug.Step(.02, 0)
    Assert ($debug.Age -gt 0 -and $debug.ForestDoor -eq $index) "Door $index plays the regular animation."
}
Assert ($debug.JumpToForestDebugPoint([Echoes.ForestDebugPoint]::Heart) -and $debug.Section -eq 'Heart' -and
    $debug.Phase -eq 'ForestPlanting' -and $debug.ForestPlantsRequired -eq 1 -and $debug.ForestLights -eq 3) 'The heart debug point starts at the regular planting spot.'
Assert ([Math]::Abs($debug.ForestFireflyRange - 1.7) -lt .001) 'Rehearsal preserves the firefly range adjustment.'
Write-Output 'Passed both forest approaches, held movement, predator and firefly ranges, and all seven debug points.'
