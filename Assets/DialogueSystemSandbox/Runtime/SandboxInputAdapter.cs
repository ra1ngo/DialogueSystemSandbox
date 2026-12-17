using DialogueSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DialogueSandbox
{
    public sealed class SandboxInputAdapter : MonoBehaviour
    {
        public IDialogueSystem Target { get; set; }
        public int SubmitCount { get; private set; }
        public int CancelCount { get; private set; }
        public void ForwardSubmit() { SubmitCount++; Target?.Submit(); }
        public void ForwardCancel() { CancelCount++; Target?.Cancel(); }
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) ForwardSubmit();
            if (keyboard.escapeKey.wasPressedThisFrame) ForwardCancel();
        }
    }
}
