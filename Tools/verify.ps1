[CmdletBinding()]
param(
    [string]$UnityPath = $env:UNITY_EDITOR_PATH,
    [string]$ProjectPath,
    [ValidateRange(1, 120)][int]$TimeoutMinutes = 15
)

$ErrorActionPreference = 'Stop'
$outputPath = $null
try {
    if (!$ProjectPath) { $ProjectPath = Split-Path -Parent $PSScriptRoot }
    $ProjectPath = (Resolve-Path -LiteralPath $ProjectPath).Path
    if (!(Test-Path -LiteralPath (Join-Path $ProjectPath 'ProjectSettings/ProjectVersion.txt'))) {
        throw 'ProjectPath is not a Unity project.'
    }
    if (!$UnityPath) {
        $UnityPath = Join-Path $env:ProgramFiles 'Unity/Hub/Editor/6000.2.8f1/Editor/Unity.exe'
    }
    $UnityPath = (Resolve-Path -LiteralPath $UnityPath).Path
    $runName = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [guid]::NewGuid().ToString('N').Substring(0, 8)
    $outputPath = Join-Path $ProjectPath "Artifacts/Verification/$runName"
    New-Item -ItemType Directory -Path $outputPath -Force | Out-Null

    function Invoke-UnityPhase {
        param([string]$Name, [string[]]$ExtraArguments)
        $logPath = Join-Path $outputPath "$Name.log"
        # Start-Process joins ArgumentList into a command line; quote all filesystem paths.
        $arguments = @('-batchmode', '-nographics', '-projectPath', ('"' + $ProjectPath + '"'), '-logFile', ('"' + $logPath + '"')) + $ExtraArguments
        $process = Start-Process -FilePath $UnityPath -ArgumentList $arguments -WindowStyle Hidden -PassThru
        if (!$process.WaitForExit($TimeoutMinutes * 60000)) {
            $process.Kill()
            $process.WaitForExit()
            throw "Unity $Name timed out after $TimeoutMinutes minutes."
        }
        $process.Refresh()
        if (!(Test-Path -LiteralPath $logPath)) { throw "Unity $Name did not produce a log." }
        $log = Get-Content -LiteralPath $logPath -Raw
        # Match compiler diagnostics only. Shader warnings and Curl error 42 are not compiler failures.
        if ($log -match '(?im)\berror CS\d+\b|^.*Scripts have compiler errors\.|^.*Compilation failed') {
            throw "Unity $Name reported compilation errors."
        }
        return $process.ExitCode
    }

    Write-Host "Unity: $UnityPath"
    Write-Host "Project: $ProjectPath"
    Write-Host "Artifacts: $outputPath"
    $compileExit = Invoke-UnityPhase -Name 'compile' -ExtraArguments @('-quit')
    if ($compileExit -ne 0) { throw "Unity compile/startup failed (exit $compileExit). Close any Editor using this project." }

    # Do not use -quit: the Test Runner owns shutdown and writes the result XML.
    function Invoke-TestPhase {
        param([string]$Name, [string]$Platform)
        $resultPath = Join-Path $outputPath "$Name-results.xml"
        $testExit = Invoke-UnityPhase -Name $Name -ExtraArguments @('-runTests', '-testPlatform', $Platform, '-testResults', ('"' + $resultPath + '"'))
        if (!(Test-Path -LiteralPath $resultPath)) { throw "$Platform test results are missing (Unity exit $testExit)." }
        [xml]$results = Get-Content -LiteralPath $resultPath -Raw
        $run = $results.SelectSingleNode('/test-run')
        if (!$run) { throw "Invalid NUnit result XML ($Platform): test-run is missing." }
        $passed = 0
        $failed = 0
        if (![int]::TryParse($run.GetAttribute('passed'), [ref]$passed) -or
            ![int]::TryParse($run.GetAttribute('failed'), [ref]$failed) -or $passed -lt 0 -or $failed -lt 0) {
            throw "Invalid NUnit result counts ($Platform)."
        }
        $result = $run.GetAttribute('result')
        Write-Host "${Platform}: passed=$passed failed=$failed result=$result UnityExit=$testExit"
        return [pscustomobject]@{ Platform = $Platform; Passed = $passed; Failed = $failed; Result = $result; Exit = $testExit }
    }

    # Run both, then judge them together so the summary always shows both.
    $phases = @(
        (Invoke-TestPhase -Name 'editmode' -Platform 'EditMode'),
        (Invoke-TestPhase -Name 'playmode' -Platform 'PlayMode')
    )
    Write-Host '--- Summary ---'
    foreach ($p in $phases) {
        $status = if ($p.Failed -gt 0) { 'FAILED' } elseif (($p.Passed + $p.Failed) -eq 0) { 'NO TESTS' } else { 'ok' }
        Write-Host ("{0}: passed={1} failed={2} ({3})" -f $p.Platform, $p.Passed, $p.Failed, $status)
    }
    foreach ($p in $phases) {
        if ($p.Failed -gt 0 -and $p.Result -match '^Failed(?:\(.*\))?$' -and $p.Exit -in @(0, 2)) {
            Write-Host "FAIL (1): $($p.Platform) tests failed."
            exit 1
        }
    }
    foreach ($p in $phases) {
        if ($p.Exit -ne 0) { throw "Unity $($p.Platform) test execution failed (exit $($p.Exit))." }
    }
    foreach ($p in $phases) {
        if (($p.Passed + $p.Failed) -eq 0) {
            Write-Host "FAIL (1): No $($p.Platform) tests executed (skipped tests do not count)."
            exit 1
        }
    }
    foreach ($p in $phases) {
        if ($p.Result -ne 'Passed' -or $p.Failed -ne 0) { throw "$($p.Platform) test run did not complete successfully." }
    }
    Write-Host 'PASS (0): Compilation, EditMode and PlayMode tests succeeded.'
    exit 0
}
catch {
    Write-Host "ERROR (2): $($_.Exception.Message)"
    if ($outputPath) { Write-Host "Artifacts: $outputPath" }
    exit 2
}
