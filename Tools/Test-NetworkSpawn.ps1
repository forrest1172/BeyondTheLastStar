param([string]$Player, [switch]$Vessel, [switch]$Survey, [switch]$Solo, [switch]$Drill, [switch]$Eva, [switch]$Seal, [switch]$Power, [switch]$Navigation, [switch]$Lift, [switch]$Transit)
if ($Transit) { $Navigation = $true }
$ErrorActionPreference = 'Stop'
if ($Lift -and ($Navigation -or $Power -or $Drill -or $Eva -or $Survey -or $Solo -or $Seal -or $Vessel)) { throw 'Use -Lift alone' }
if ($Navigation -and ($Power -or $Drill -or $Eva -or $Survey -or $Solo -or $Seal -or $Vessel)) { throw 'Use -Navigation alone' }
if ($Power -and ($Drill -or $Eva -or $Survey -or $Solo -or $Seal -or $Vessel)) { throw 'Use -Power alone' }
if ($Seal) { $Survey = $true }
if ($Solo -and !$Survey) { throw 'Use -Solo with -Survey' }
if ($Survey) { $Vessel = $true }
if ($Drill -and ($Survey -or $Solo -or $Vessel)) { throw 'Use -Drill alone' }
if ($Eva -and ($Survey -or $Solo -or $Vessel -or $Drill)) { throw 'Use -Eva alone' }
$scene = if ($Lift -or $Transit) { 'KestrelTest' } elseif ($Navigation -or $Power -or $Drill -or $Eva -or $Seal) { 'FourDeckTest' } elseif ($Vessel) { 'VesselTest' } else { 'NetworkTest' }
if (!$Player) { $Player = "$PSScriptRoot/../Builds/$scene/$scene.exe" }
$scenario = if ($Lift) { '-testLift' } elseif ($Navigation) { '-testNavigation' } elseif ($Power) { '-testPower' } elseif ($Eva) { '-testEva' } elseif ($Drill) { '-testDrill' } elseif ($Solo) { '-testSurvey -soloSurvey' } elseif ($Survey) { '-testSurvey' } elseif ($Vessel) { '-testVessel' } else { '-testMovement' }
if ($Seal) { $scenario += ' -testSeal' }
$checks = if ($Vessel) { 'VESSEL','FLIGHT','ORIGIN','SYSTEM' } else { 'MOVE','GRAVITY','FRAME' }
$exe = (Resolve-Path -LiteralPath $Player).Path
$run = [guid]::NewGuid().ToString('N')
$peers = @()
try {
    $roles = if ($Eva -or $Navigation) { 'Host','Client','Late' } elseif ($Solo) { 'Host' } else { 'Host','Client' }
    foreach ($role in $roles) {
        $log = Join-Path $env:TEMP "Beyond-$run-$role.log"
        $seed = if ($role -eq 'Host') { 81421 } else { 17 }
        if ($role -eq 'Late') {
            $limit = (Get-Date).AddSeconds(60)
            $ready = if ($Transit) { 'TRANSIT OUT owner=0' } elseif ($Navigation) { 'NAV PASS owner=0' } else { 'EVA OUTSIDE' }
            while (!(Test-Path -LiteralPath $peers[0].Log) -or
                !(Select-String -LiteralPath $peers[0].Log -Pattern $ready)) {
                if ((Get-Date) -gt $limit) { throw "Late join timed out waiting for $ready" }
                Start-Sleep -Milliseconds 200
            }
        }
        $startRole = if ($role -eq 'Late') { 'Client' } else { $role }
        $process = Start-Process -FilePath $exe -WindowStyle Hidden -PassThru -ArgumentList @(
            "-test$startRole", $scenario, "-systemSeed $seed", '-batchmode', '-nographics', "-logFile `"$log`""
        )
        $peers += [pscustomobject]@{ Process = $process; Log = $log }
        Write-Output "$role log $log"
        if ($role -eq 'Host') { Start-Sleep -Seconds 4 }
    }
    $deadline = (Get-Date).AddSeconds($(if ($Transit) { 260 } else { 120 }))
    do {
        Start-Sleep -Milliseconds 500
        $matchesFound = @()
        foreach ($peer in $peers) {
            if ($peer.Process.HasExited) { throw "Player exited. Check $($peer.Log)" }
            if (Test-Path -LiteralPath $peer.Log) {
                $lines = Get-Content -LiteralPath $peer.Log
                if ($Lift) {
                    if ($lines -match 'Lift rider lost floor') { throw 'Lift floor separation' }
                    $id = $matchesFound.Count
                    $matchesFound += @(Select-String -LiteralPath $peer.Log -Pattern "LIFT PASS owner=$id " | Select-Object -First 1)
                    continue
                }
                if ($Transit) {
                    $id = $matchesFound.Count
                    $matchesFound += @(Select-String -LiteralPath $peer.Log -Pattern "TRANSIT PASS owner=$id seed=81421 trip=2-3-7-2" | Select-Object -First 1)
                    continue
                }
                if ($Navigation) {
                    if ($lines -match 'NAV unauthorized') { throw 'Navigation authority failure' }
                    $id = $matchesFound.Count
                    $matchesFound += @(Select-String -LiteralPath $peer.Log -Pattern "NAV PASS owner=$id seed=81421 target=3" | Select-Object -First 1)
                    continue
                }
                if ($Eva) {
                    if ($lines -match 'EVA (unauthorized|inward|repeated)') { throw 'EVA validation failed' }
                    $id = $matchesFound.Count
                    $matchesFound += @(Select-String -LiteralPath $peer.Log -Pattern "EVA PASS observer=$id " | Select-Object -First 1)
                    continue
                }
                if ($Power) {
                    if ($lines -match 'Power access allowed') { throw 'Engineering authority check failed' }
                    $id = $matchesFound.Count
                    $matchesFound += @(Select-String -LiteralPath $peer.Log -Pattern "POWER PASS owner=$id restored=90" | Select-Object -First 1)
                    continue
                }
                if ($Drill) {
                    $owner = $matchesFound.Count
                    $matchesFound += @(Select-String -LiteralPath $peer.Log -Pattern "DRILL PASS owner=$owner " | Select-Object -First 1)
                    continue
                }
                if ($Seal) {
                    $id = $matchesFound.Count
                    $matchesFound += @(Select-String -LiteralPath $peer.Log -Pattern "SEAL PASS owner=$id cargo=0 remaining=10" | Select-Object -First 1)
                    continue
                }
                if ($Survey) {
                    $matchesFound += @(Select-String -LiteralPath $peer.Log -Pattern 'SURVEY PASS owner=(\d+) ore=(\w+) solo=(\w+) recovered=(\w+) cargo=2 remaining=10' | Select-Object -First 1)
                    continue
                }
                $complete = $true
                foreach ($check in $checks) {
                    foreach ($owner in 0,1) {
                        if (!($lines -match "$check PASS owner=$owner ")) { $complete = $false }
                    }
                }
                if ($complete) {
                    $matchesFound += @(Select-String -LiteralPath $peer.Log -Pattern 'SPAWN PASS local=(\d+) owners=(0,1|1,0)' | Select-Object -First 1)
                }
            }
        }
        if (($Eva -or $Navigation) -and $matchesFound.Count -eq 3) { $matchesFound.Line; return }
        if (($Lift -or $Drill -or $Power) -and $matchesFound.Count -eq 2) {
            $matchesFound.Line
            return
        }
        if ($Seal -and $matchesFound.Count -eq $peers.Count) { $matchesFound.Line; return }
        if ($Survey -and $matchesFound.Count -eq $peers.Count) {
            $ore = $matchesFound[0].Matches[0].Groups[2].Value
            for ($i=0; $i -lt $peers.Count; $i++) {
                $match = $matchesFound[$i].Matches[0].Groups
                if ($match[1].Value -ne "$i" -or $match[2].Value -ne $ore -or $ore -eq 'Unknown' -or
                    $match[3].Value -ne $Solo.ToString() -or (!$Solo -and $match[4].Value -ne 'True')) {
                    throw 'Survey results did not agree'
                }
            }
            $matchesFound.Line
            return
        }
        if (!$Navigation -and !$Survey -and !$Eva -and $matchesFound.Count -eq 2) {
            if ($Vessel) {
                $samples = foreach ($peer in $peers) {
                    $result = Select-String -LiteralPath $peer.Log -Pattern 'SYSTEM PASS owner=0 seed=81421 moon=(.+)' | Select-Object -First 1
                    if (!$result) { throw 'Host seed did not replicate' }
                    $result.Matches[0].Groups[1].Value
                }
                if ($samples[0] -ne $samples[1]) { throw 'Moon position mismatch at fixed epoch' }
            }
            $matchesFound.Line
            foreach ($peer in $peers) { (Select-String -LiteralPath $peer.Log -Pattern 'PASS owner=').Line }
            if ($matchesFound[0].Line -notmatch 'local=0 ' -or $matchesFound[1].Line -notmatch 'local=1 ') {
                throw 'Unexpected player ownership'
            }
            return
        }
    } while ((Get-Date) -lt $deadline)
    throw "Timed out waiting for $scenario. See the player logs above."
}
finally {
    foreach ($peer in $peers) {
        if (!$peer.Process.HasExited) {
            $null = $peer.Process.CloseMainWindow()
            if (!$peer.Process.WaitForExit(3000)) { $peer.Process.Kill() }
        }
    }
}
