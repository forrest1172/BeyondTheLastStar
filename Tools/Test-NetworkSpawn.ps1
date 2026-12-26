param([string]$Player = "$PSScriptRoot/../Builds/NetworkTest/NetworkTest.exe")
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $Player).Path
$run = [guid]::NewGuid().ToString('N')
$peers = @()
try {
    foreach ($role in 'Host','Client') {
        $log = Join-Path $env:TEMP "Beyond-$run-$role.log"
        $process = Start-Process -FilePath $exe -WindowStyle Hidden -PassThru -ArgumentList @(
            "-test$role", '-testMovement', '-batchmode', '-nographics', "-logFile `"$log`""
        )
        $peers += [pscustomobject]@{ Process = $process; Log = $log }
        Write-Output "$role log $log"
        if ($role -eq 'Host') { Start-Sleep -Seconds 4 }
    }
    $deadline = (Get-Date).AddSeconds(40)
    do {
        Start-Sleep -Milliseconds 500
        $matchesFound = @()
        foreach ($peer in $peers) {
            if ($peer.Process.HasExited) { throw "Player exited. Check $($peer.Log)" }
            if (Test-Path -LiteralPath $peer.Log) {
                $lines = Get-Content -LiteralPath $peer.Log
                if (($lines -match 'MOVE PASS owner=0 ') -and ($lines -match 'MOVE PASS owner=1 ') -and
                    ($lines -match 'GRAVITY PASS owner=0 ') -and ($lines -match 'GRAVITY PASS owner=1 ') -and
                    ($lines -match 'FRAME PASS owner=0 ') -and ($lines -match 'FRAME PASS owner=1 ')) {
                    $matchesFound += @(Select-String -LiteralPath $peer.Log -Pattern 'SPAWN PASS local=(\d+) owners=(0,1|1,0)' | Select-Object -First 1)
                }
            }
        }
        if ($matchesFound.Count -eq 2) {
            $matchesFound.Line
            foreach ($peer in $peers) { (Select-String -LiteralPath $peer.Log -Pattern 'MOVE PASS|GRAVITY PASS|FRAME PASS').Line }
            if ($matchesFound[0].Line -notmatch 'local=0 ' -or $matchesFound[1].Line -notmatch 'local=1 ') {
                throw 'Unexpected player ownership'
            }
            return
        }
    } while ((Get-Date) -lt $deadline)
    throw 'Timed out waiting for both peers to confirm spawn, movement, gravity and frame transfer'
}
finally {
    foreach ($peer in $peers) {
        if (!$peer.Process.HasExited) {
            $null = $peer.Process.CloseMainWindow()
            if (!$peer.Process.WaitForExit(3000)) { $peer.Process.Kill() }
        }
    }
}
