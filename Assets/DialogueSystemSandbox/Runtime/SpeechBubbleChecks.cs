using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSandbox
{
    public sealed class SpeechBubbleChecks : MonoBehaviour
    {
        public string Result { get; private set; } = "Idle";
        private int passed;
        private SpeechBubbleDemo demo;
        private VisualElement Panel => demo.Root.parent;
        private static IEnumerator Layout()
        {
            yield return null;
            yield return null;
            yield return null;
        }

        public void Run()
        {
            demo = GetComponent<SpeechBubbleDemo>();
            if (demo.Testing || demo.Actors == null) return;
            demo.Testing = true;
            passed = 0;
            Result = "Running";
            StartCoroutine(Validate());
        }

        private void Check(bool condition, string description)
        {
            if (!condition)
            {
                Result = "Failed: " + description;
                throw new InvalidOperationException(Result);
            }
            passed++;
        }

        private sealed class GlyphSamples
        {
            public bool Moved, Tinted;
            private string position, tint;

            public void Observe(TextElement.GlyphsEnumerable glyphs)
            {
                foreach (var glyph in glyphs)
                {
                    if (string.IsNullOrEmpty(glyph.linkID)) continue;
                    var vertex = glyph.vertices[0];
                    var point = vertex.position.ToString("F3");
                    var color = vertex.tint.ToString();
                    position ??= point;
                    tint ??= color;
                    Moved |= point != position;
                    Tinted |= color != tint;
                    break;
                }
            }
        }

        private IEnumerator Validate()
        {
            var a = demo.Actors[0];
            var b = demo.Actors[1];
            var cam = demo.targetCamera;
            try
            {
                demo.Replay();
                yield return Layout();
                var labels = Panel.Query<Label>("speech-bubble-text").ToList();
                Check(labels.Count == 2, "two bubbles");
                var first = labels.Find(l => l.text.Contains("Hey"));
                var second = labels.Find(l => l.text.Contains("colors"));
                Check(first != null && second != null && !first.text.Contains("[effect"), "shared rich text rendering");
                var box = first.parent.parent;
                var host = box.parent;
                var tail = box.Q("speech-bubble-tail");
                Check(box.layout.width > 0 && tail.layout.width > 0, "template and USS loaded");
                var wave = new GlyphSamples();
                var rainbow = new GlyphSamples();
                first.PostProcessTextVertices += wave.Observe;
                second.PostProcessTextVertices += rainbow.Observe;
                try { yield return new WaitForSecondsRealtime(.6f); }
                finally
                {
                    first.PostProcessTextVertices -= wave.Observe;
                    second.PostProcessTextVertices -= rainbow.Observe;
                }
                Check(wave.Moved, "wave moves rendered glyphs");
                Check(rainbow.Tinted, "rainbow changes rendered glyph tint");
                float x = box.worldBound.center.x;
                a.transform.position = cam.ViewportToWorldPoint(new Vector3(.5f,.5f,10));
                yield return Layout();
                Check(box.worldBound.center.x > x + 5, "follows the anchor");
                a.transform.position = cam.ViewportToWorldPoint(new Vector3(.01f,.99f,10));
                yield return Layout();
                Check(box.layout.x >= 7 && tail.resolvedStyle.display == DisplayStyle.None, "edge clamp and below-anchor fallback");
                a.transform.position = cam.ViewportToWorldPoint(new Vector3(1.2f,.5f,10));
                yield return Layout();
                Check(host.resolvedStyle.visibility == Visibility.Hidden && second.visible, "offscreen isolation");
                a.transform.position = cam.ViewportToWorldPoint(new Vector3(.5f,.5f,-1));
                yield return Layout();
                Check(host.resolvedStyle.visibility == Visibility.Hidden, "behind camera");
                a.transform.position = cam.ViewportToWorldPoint(new Vector3(.5f,.5f,10));
                yield return Layout();
                Check(host.visible && tail.resolvedStyle.display == DisplayStyle.Flex, "return on screen");
                a.Show("Replacement", 5);
                yield return Layout();
                Check(first.text.Contains("Replacement") && Panel.Query<Label>("speech-bubble-text").ToList().Count == 2, "replace in place");
                a.Hide();
                yield return Layout();
                Check(host.resolvedStyle.display == DisplayStyle.None && second.parent.parent.parent.resolvedStyle.display == DisplayStyle.Flex, "independent Hide");
                a.Show("Temporary", .1f);
                yield return new WaitForSeconds(.2f);
                yield return Layout();
                Check(host.resolvedStyle.display == DisplayStyle.None, "timer expiry");
                a.enabled = false;
                yield return Layout();
                Check(host.parent == null, "detach on disable");
                a.enabled = true;
                a.Show("Back");
                yield return Layout();
                Check(Panel.Query<Label>("speech-bubble-text").ToList().Exists(l => l.text.Contains("Back")), "re-enable");
                Result = "Passed: " + passed;
                Debug.Log("SpeechBubble " + Result);
            }
            finally
            {
                a.enabled = true;
                demo.Testing = false;
                demo.Replay();
            }
        }
    }
}
