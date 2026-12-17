# Requires Unity CLI and the Sandbox open in the Unity Editor with Pipeline running.
$ErrorActionPreference = 'Stop'
$project = $PSScriptRoot
$output = Join-Path $project 'ValidationResults'
New-Item -ItemType Directory -Force -Path $output | Out-Null

function Invoke-DialoguePipeline {
    # Domain reload can briefly disconnect Pipeline. Only retry read-only status queries.
    for ($attempt = 0; $attempt -lt 5; $attempt++) {
        $json = & unity command --project-path $project --json @args
        if ($LASTEXITCODE -eq 0 -or $args[1] -ne 'status') { break }
        Start-Sleep -Seconds 2
    }
    if ($LASTEXITCODE -ne 0) { throw "Unity command failed: $args" }
    return ($json -join "`n" | ConvertFrom-Json)
}

function Wait-DialogueEditor {
    $deadline = [DateTime]::UtcNow.AddSeconds(90)
    do {
        $editor = Invoke-DialoguePipeline editor status
        if ($editor.sceneDirty) { throw 'Save the modified scene before running tests.' }
        if ($editor.status -eq 'ready' -and $editor.playMode -eq 'stopped' -and
            !$editor.compiling -and !$editor.domainReloadInProgress) {
            $console = Invoke-DialoguePipeline console status
            if ($console.groundTruth.compilationFailed) { throw 'Unity compilation failed.' }
            return
        }
        Start-Sleep -Seconds 1
    } while ([DateTime]::UtcNow -lt $deadline)
    throw 'Editor did not become ready. Check Play Mode, compilation and pending dialogs.'
}

function Invoke-DialogueTests($mode, $assembly, $minimum, $fixtures) {
    Wait-DialogueEditor
    $run = Invoke-DialoguePipeline test run --mode $mode --filter-type Assembly --filter $assembly --async-tests
    $id = $run.operation.id
    if (!$id) { throw "Missing run ID for $assembly" }
    $deadline = [DateTime]::UtcNow.AddMinutes(5)
    do {
        Start-Sleep -Seconds 2
        $report = Invoke-DialoguePipeline test status --id $id
        if ($report.status -in 'completed','failed','cancelled') { break }
    } while ([DateTime]::UtcNow -lt $deadline)
    $report | ConvertTo-Json -Depth 12 | Set-Content -Encoding UTF8 (Join-Path $output "$assembly.json")
    $summary = $report.summary
    Write-Host "$assembly $($report.status)  $($summary.passed)/$($summary.total) passed"
    foreach ($test in $report.results) {
        if ($test.status -ne 'Passed') { Write-Host "$($test.fullName) $($test.message)" }
    }
    if ($report.status -ne 'completed' -or $summary.total -lt $minimum -or
        $summary.passed -ne $summary.total -or @($report.results).Count -ne $summary.total) {
        throw "Failed or incomplete run: $assembly"
    }
    foreach ($fixture in $fixtures) {
        if (!($report.results.fullName -like "DialogueSystem.Tests.$fixture.*")) {
            throw "Missing fixture: $fixture"
        }
    }
}

Wait-DialogueEditor
Invoke-DialoguePipeline asset refresh | Out-Null
Invoke-DialogueTests editor DialogueSystem.Tests.EditMode 41 @('DialogueTests','TextTests')
Invoke-DialogueTests playmode DialogueSystem.Tests.PlayMode 45 @('DialoguePlaybackTests','SpeechBubbleTests')
Wait-DialogueEditor
Write-Host 'DialogueSystem tests passed.'
