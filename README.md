# Dialogue System Sandbox

Clone [DialogueSystem](https://github.com/ra1ngo/DialogueSystem) and this repository into sibling directories named `DialogueSystem` and `DialogueSystemSandbox`. Unity resolves the local package from `Packages/manifest.json` using `file:../../DialogueSystem`.

Open **DialogueSystemSandbox** in Unity **6000.5.6f1**. Open [DialogueBasic](Assets/DialogueSystemSandbox/Scenes/DialogueBasic.unity) and enter Play Mode. Press Enter or Space to advance, Escape to cancel, and R to restart.

## Package regression tests

Use DialogueSystem 0.3.0 or later for this baseline. The demo requests playback at startup. Lifecycle tests cover early requests, scene unload and resizing during typing, waits, pauses and completed pages. Completion tests exercise coroutine waits, all four terminal results, independent speakers, cancellation during text events, panel loss and teardown. Status queries retry brief Pipeline disconnects during domain reload. The runner never retries the command that starts a suite.

Save scene edits, stop Play Mode and leave this project open in Unity with Pipeline connected. Run from the Sandbox directory in PowerShell with Unity CLI on PATH.

```powershell
./Run-DialogueTests.ps1
```

The script refreshes assets, checks Editor readiness and runs both test assemblies sequentially. It rejects failures, skips, missing fixtures and totals below the current baseline (41 Edit Mode, 45 Play Mode). Update the minimums in the script when intentionally changing coverage. Per-run results overwrite `ValidationResults/DialogueSystem.Tests.EditMode.json` and `ValidationResults/DialogueSystem.Tests.PlayMode.json` as each suite finishes.

Alternatively use Window > General > Test Runner and select each DialogueSystem test assembly. These Editor tests use the package prefab without regenerating the demo scenes. The separate demo probes and Windows build below remain available.

## Speech bubbles

Open [SpeechBubbleBasic](Assets/DialogueSystemSandbox/Scenes/SpeechBubbleBasic.unity) in the same project and enter Play Mode. Both speakers move. The orange speaker leaves the viewport and returns. The demo repeats every ten seconds. Press **R** to replay or **Space** to hide both bubbles until the next cycle.

Press **T** in the Game view to execute the 15 runtime checks. The Console should report `SpeechBubble Passed: 15`. The checks cover independent playback, markup, template styling, rendered glyph motion and tint, tracking, edge placement, clipping, return, replacement, dismissal, expiry and disable/enable. The demo restarts afterwards. For CLI automation call `SpeechBubbleChecks.Run()` once the actors exist and read `Result` in Play Mode.

## Automated validation for DialogueBasic

Use a separate checkout or save your work and close the project first. The runner **recreates DialogueBasic** and writes screenshots, logs and a Windows development build to the ignored `ValidationResults/` folder. Use Windows with graphics enabled and Windows build support. Run from the Sandbox root in PowerShell.

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.5.6f1\Editor\Unity.exe"
& $unity -batchmode -projectPath $PWD.Path -executeMethod SandboxValidation.Run -dialogueValidation -logFile "$PWD\ValidationResults.log" | Out-Host
Get-Content ValidationResults/result.txt, ValidationResults/build.txt
```

The runner exits after Play Mode and the build. Check the exit code and the fresh result files. See [the demo notes](Assets/DialogueSystemSandbox/README.md) for the scope of the probes.
