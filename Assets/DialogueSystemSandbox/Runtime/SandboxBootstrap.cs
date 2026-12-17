using System.Collections;
using DialogueSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DialogueSandbox
{
    public sealed class SandboxBootstrap : MonoBehaviour
    {
        public DialogueView view;
        public DialoguePresentationSettings presentations;
        public SandboxInputAdapter input;
        public DialogueController Controller { get; private set; }
        public SandboxLocalization Localization { get; private set; }
        public bool Ready { get; private set; }
        private IEnumerator Start()
        {
            Localization = new SandboxLocalization();
            Controller = new DialogueController(view, Localization, new DialoguePresentationResolver(presentations));
            input.Target = Controller;
            yield return new WaitUntil(() => view.IsBootstrapped);
            Ready = true;
            if (!System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == "-dialogueValidation")) StartDemo();
        }
        public void StartDemo()
        {
            Controller.StartDialogue(new DialogueSystem.Dialogue { lines = new[] {
                Line("intro"), Line("long"), Line("typing"), Line("effects"), Line("system", "system"), Line("fallback", "unknown")
            }});
        }
        public static DialogueLine Line(string key, string presentation = "standard") => new DialogueLine { speakerKey = "speaker", textKey = key, presentation = presentation };
        private void Update()
        {
            if (Ready && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) StartDemo();
        }
        private void OnDestroy()
        {
            if (input != null) input.Target = null;
            Controller?.Dispose();
        }
    }
}
