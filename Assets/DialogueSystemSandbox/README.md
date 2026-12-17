# DialogueSystem Sandbox

Open `Scenes/DialogueBasic.unity` in Unity 6000.5.6f1 and enter Play Mode.

- Enter / Space: Submit.
- Escape: Cancel.
- R: restart the demonstration.

The scene uses the adjacent local UPM package, not copied runtime code. Its in-memory localization and input adapter belong only to this Sandbox.

For the instrumented validation run, launch Unity with this project and `-batchmode -executeMethod SandboxValidation.Run -dialogueValidation -logFile <path>`. Keep graphics enabled. This recreates the dedicated DialogueBasic scene, enters Play Mode, injects keyboard events, checks playback/rendering, captures the UI panel to PNG and builds a Windows development player. Results are written to the project-root `ValidationResults` directory. The runtime probes stay disabled during normal manual Play Mode.

The probes use reflection only for observing existing package state; they do not add a production completion or session API. Temporary panel render targets used for image capture are restored without saving the package assets.
