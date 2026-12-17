using System.Collections;
using DialogueSystem.SpeechBubble;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DialogueSandbox
{
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class SpeechBubbleDemo : MonoBehaviour
    {
        public Camera targetCamera;
        public VisualTreeAsset template;
        public SpeechBubbleController[] Actors { get; private set; }
        public VisualElement Root { get; private set; }
        public bool Testing { get; set; }

        private PanelRenderer panel;
        private readonly VisualElement[] markers = new VisualElement[2];
        private float started;

        private void OnEnable()
        {
            panel = GetComponent<PanelRenderer>();
            panel.RegisterUIReloadCallback(Compose);
        }

        private void OnDisable()
        {
            panel.UnregisterUIReloadCallback(Compose);
            Root?.RemoveFromHierarchy();
            Root = null;
        }

        private void Compose(PanelRenderer renderer, VisualElement parent)
        {
            Root?.RemoveFromHierarchy();
            Root = new VisualElement { name = "demo-overlay", pickingMode = PickingMode.Ignore };
            Root.StretchToParentSize();
            parent.Add(Root);
            Caption("SPEECH BUBBLES", 20, 22, Color.white);
            Caption("R   Replay      /      Space   Hide      /      T   Run checks", 14, null, new Color(.65f,.77f,.9f));
            for (int i = 0; i < markers.Length; i++)
            {
                var body = new VisualElement();
                body.style.position = Position.Absolute;
                body.style.width = 48;
                body.style.height = 38;
                body.style.backgroundColor = i == 0 ? new Color(.31f,.88f,.81f) : new Color(1,.66f,.32f);
                body.style.borderTopLeftRadius = body.style.borderTopRightRadius = 18;
                body.style.borderBottomLeftRadius = body.style.borderBottomRightRadius = 10;
                foreach (int x in new[] { 13, 29 })
                {
                    var eye = new VisualElement();
                    eye.style.position = Position.Absolute;
                    eye.style.left = x;
                    eye.style.top = 13;
                    eye.style.width = 6;
                    eye.style.height = 11;
                    eye.style.backgroundColor = new Color(.05f,.1f,.2f);
                    body.Add(eye);
                }
                Root.Add(body);
                markers[i] = body;
            }
        }

        private void Caption(string text, int size, int? top, Color color)
        {
            var label = new Label(text);
            label.style.position = Position.Absolute;
            label.style.left = label.style.right = 0;
            if (top.HasValue) label.style.top = top.Value;
            else label.style.bottom = 24;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.fontSize = size;
            label.style.color = color;
            Root.Add(label);
        }

        private IEnumerator Start()
        {
            yield return new WaitUntil(() => Root?.panel != null && Root.contentRect.width > 0);
            Actors = new SpeechBubbleController[2];
            for (int i = 0; i < Actors.Length; i++)
            {
                var actor = new GameObject(i == 0 ? "Scout" : "Courier");
                actor.transform.SetParent(transform);
                var anchor = actor.AddComponent<SpeechBubbleAnchor>();
                Actors[i] = actor.AddComponent<SpeechBubbleController>();
                Actors[i].Configure(anchor, targetCamera, panel, template);
            }
            Replay();
        }

        public void Replay()
        {
            started = Time.time;
            MoveActors(0);
            Actors[0].Show("[effect=wave]Hey, over here![/effect]", 9);
            Actors[1].Show("I brought [effect=rainbow]colors[/effect].", 9);
        }

        private void MoveActors(float t)
        {
            Actors[0].transform.position = targetCamera.ViewportToWorldPoint(
                new Vector3(.28f + .09f * Mathf.Sin(1.5f*t), .53f + .07f * Mathf.Sin(t), 10));
            Actors[1].transform.position = targetCamera.ViewportToWorldPoint(
                new Vector3(.72f + .37f * Mathf.Sin(Mathf.Clamp(t - 4, 0, Mathf.PI)), .38f, 10));
        }

        private void Update()
        {
            if (Actors == null || Testing) return;
            var keys = Keyboard.current;
            if (keys != null && keys.tKey.wasPressedThisFrame)
            {
                GetComponent<SpeechBubbleChecks>().Run();
                return;
            }
            if (Time.time - started >= 10 || (keys != null && keys.rKey.wasPressedThisFrame)) Replay();
            if (keys != null && keys.spaceKey.wasPressedThisFrame)
                foreach (var actor in Actors) actor.Hide();
            MoveActors(Time.time - started);
        }

        private void LateUpdate()
        {
            if (Actors == null || Root?.panel == null) return;
            for (int i = 0; i < Actors.Length; i++)
            {
                var world = Actors[i].transform.position;
                var point = Root.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(Root.panel, world, targetCamera));
                markers[i].style.display = targetCamera.WorldToViewportPoint(world).z > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                markers[i].style.left = point.x - 24;
                markers[i].style.top = point.y + 4;
            }
        }
    }
}
