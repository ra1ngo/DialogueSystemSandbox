using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using DialogueSystem;
using DialogueSystem.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace DialogueSandbox
{
    // Sandbox-only instrumentation; intentionally not part of the package API or package tests.
    public sealed class SandboxRuntimeValidation : MonoBehaviour
    {
        public static bool Done;
        public static readonly List<string> Checks = new List<string>();
        public SandboxBootstrap bootstrap;
        private VisualElement root;
        private Label label;
        private Keyboard keyboard;
        private int events;
        private readonly Dictionary<string, HashSet<string>> glyphSamples = new Dictionary<string, HashSet<string>>();
        private DialogueController Controller => bootstrap.Controller;
        private DialogueView View => bootstrap.view;
        private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
        private bool Visible => root.resolvedStyle.visibility == Visibility.Visible;
        private void Check(bool value, string name)
        {
            if (!value) throw new Exception("SANDBOX FAIL: " + name + " text=" + label?.text + " typing=" + View.IsTyping + " waiting=" + View.IsWaiting + " submits=" + bootstrap.input.SubmitCount + " classes=" + (root == null ? "none" : string.Join(",", root.GetClasses())) + " bottom=" + root?.resolvedStyle.bottom + " top=" + root?.resolvedStyle.top + " speaker=" + Field<Label>(View, "dialogueSpeaker")?.resolvedStyle.display);
            Checks.Add(name);
            Debug.Log("SANDBOX PASS: " + name);
        }
        private void StartLine(string text, string presentation = "standard")
        {
            bootstrap.Localization.Strings["probe"] = text;
            Controller.StartDialogue(new DialogueSystem.Dialogue { lines = new[] { SandboxBootstrap.Line("probe", presentation) } });
        }
        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        private IEnumerator Ready()
        {
            float until = Time.realtimeSinceStartup + 20;
            while (!bootstrap.Ready && Time.realtimeSinceStartup < until) yield return null;
            Check(bootstrap.Ready && View.IsBootstrapped, "view bootstrapped in Play Mode");
        }
        private IEnumerator CapturePanel(string name)
        {
            var settings = View.GetComponent<PanelRenderer>().panelSettings;
            var previous = settings.targetTexture;
            var target = new RenderTexture(1280, 720, 24);
            target.Create();
            settings.targetTexture = target;
            yield return new WaitForSecondsRealtime(0.3f);
            var active = RenderTexture.active;
            RenderTexture.active = target;
            var pixels = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
            pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            pixels.Apply();
            File.WriteAllBytes("ValidationResults/" + name + ".png", pixels.EncodeToPNG());
            RenderTexture.active = active;
            settings.targetTexture = previous;
            Destroy(pixels);
            target.Release();
            Destroy(target);
            yield return new WaitForSecondsRealtime(0.2f);
        }
        private IEnumerator Start()
        {
            if (!Array.Exists(Environment.GetCommandLineArgs(), a => a == "-dialogueValidation")) yield break;
            Done = false;
            Checks.Clear();
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            #if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            #endif
            yield return Ready();
            root = Field<VisualElement>(View, "dialogueRoot");
            label = Field<Label>(View, "dialogueText");
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
            Check(!Visible, "UI hidden before StartDialogue");
            View.TextEventTriggered += OnEvent;

            StartLine("First [wait]Second[event=validation-event][page]Third");
            yield return null;
            Check(Visible && View.IsTyping, "start shows UI and begins ordinary typing");
            Check(Field<Label>(View, "dialogueSpeaker").text == "Sandbox guide", "Sandbox localization resolves speaker");
            yield return Press(Key.Enter);
            Check(View.IsWaiting && label.text.Contains("First") && !label.text.Contains("Second"), "Enter while typing reveals only until wait");
            yield return Press(Key.Space);
            Check(View.IsTyping && !View.IsWaiting, "Space at wait continues before page advance");
            yield return Press(Key.Enter);
            Check(!View.IsTyping && !View.IsWaiting && events == 1 && label.text.Contains("Second"), "complete executes text event once and completes current page");
            yield return Press(Key.Enter);
            Check(Field<int>(Controller, "currentPageIndex") == 1, "Submit after reveal advances explicit page");
            yield return Press(Key.Enter);
            yield return Press(Key.Enter);
            Check(!Visible, "last page and last line close dialogue");
            yield return Press(Key.Escape);
            Check(!Visible, "Escape while inactive is harmless");

            StartLine("Cancel an active dialogue");
            yield return Press(Key.Escape);
            Check(!Visible && !View.IsTyping, "Escape closes active dialogue and stops typewriter");

            bootstrap.Localization.Strings["one"] = "ONE";
            bootstrap.Localization.Strings["two"] = "TWO";
            Controller.StartDialogue(new DialogueSystem.Dialogue { lines = new[] { SandboxBootstrap.Line("one", "system"), SandboxBootstrap.Line("two", "system") } });
            yield return null;
            Check(label.text == "ONE", "first dialogue line localized");
            yield return Press(Key.Enter);
            Check(label.text == "TWO", "Submit after final page advances line");
            yield return Press(Key.Enter);
            Check(!Visible, "multiple-line dialogue finishes");

            StartLine("STANDARD", "standard");
            View.CompleteText();
            yield return new WaitForSecondsRealtime(0.5f);
            var speaker = Field<Label>(View, "dialogueSpeaker");
            Check(root.ClassListContains("dialogue-standard") && speaker.resolvedStyle.display == DisplayStyle.Flex && Math.Abs(root.parent.layout.height - root.layout.yMax - 40) < 1, "standard class, bottom position, speaker visible");
            Debug.Log("SANDBOX LAYOUT standard: root=" + root.layout + " parent=" + root.parent.layout + " panel=" + root.panel.visualTree.layout);
            yield return CapturePanel("standard");
            StartLine("SYSTEM[event=must-not-run][wait]", "system");
            yield return new WaitForSecondsRealtime(0.15f);
            Check(root.ClassListContains("dialogue-system") && speaker.resolvedStyle.display == DisplayStyle.None && Math.Abs(root.resolvedStyle.top - 40) < 1, "system class, top position, speaker hidden");
            Debug.Log("SANDBOX LAYOUT system: root=" + root.layout + " parent=" + root.parent.layout + " panel=" + root.panel.visualTree.layout);
            Check(!View.IsTyping && !View.IsWaiting && events == 1, "Instant presentation retains command-skipping semantics");
            yield return CapturePanel("system");
            StartLine("Fallback", "does-not-exist");
            yield return null;
            Check(root.ClassListContains("dialogue-standard"), "unknown presentation falls back to standard");

            string longText = bootstrap.Localization.Get("long");
            StartLine(longText);
            yield return null;
            var pages = Field<string[]>(Controller, "currentPages");
            Check(pages.Length > 1, "automatic pagination creates multiple pages");
            var words = new List<string>();
            for (int i = 0; i < pages.Length; i++)
            {
                Check(TextMarkupValidator.Validate(TextTokenParser.Parse(pages[i])).Count == 0 && View.CanFitText(pages[i]), "page " + i + " markup balanced and fits viewport");
                View.CompleteText();
                yield return null;
                words.AddRange(Regex.Matches(label.text, @"word\d{3}").Cast<Match>().Select(m => m.Value));
                bootstrap.input.ForwardSubmit();
                yield return null;
            }
            Check(words.SequenceEqual(Enumerable.Range(0, 100).Select(i => "word" + i.ToString("D3"))) && !Visible, "all 100 ordinary words displayed once in order across pages");

            StartLine("A[pause=0.6]B");
            yield return new WaitForSecondsRealtime(0.25f);
            Check(label.text == "A" && View.IsTyping, "pause holds text during timed interval");
            yield return new WaitForSecondsRealtime(0.65f);
            Check(label.text == "AB" && !View.IsTyping, "pause resumes automatically");
            StartLine("[speed=2]AB[/speed][instant]XYZ[/instant][speed=100]CD[/speed]");
            yield return new WaitForSecondsRealtime(0.25f);
            Check(label.text == "A", "slow speed scope delays next character");
            yield return new WaitForSecondsRealtime(1.0f);
            Check(label.text == "ABXYZCD" && !View.IsTyping, "speed restoration and inline instant complete in order");
            StartLine("A.B");
            yield return new WaitForSecondsRealtime(0.10f);
            Check(label.text == "A.", "sentence punctuation cadence delays following character");
            yield return new WaitForSecondsRealtime(0.3f);
            Check(label.text == "A.B" && !View.IsTyping, "punctuation cadence resumes");

            StartLine(bootstrap.Localization.Get("effects"));
            View.CompleteText();
            label.PostProcessTextVertices += ObserveGlyphs;
            yield return new WaitForSecondsRealtime(0.25f);
            Check(label.text.Contains("<b>") && label.text.Contains("<i>") && label.text.Contains("<style=\"warning\">"), "rich formatting and named style reach UI Toolkit");
            yield return CapturePanel("effects-a");
            yield return new WaitForSecondsRealtime(0.75f);
            yield return CapturePanel("effects-b");
            yield return new WaitForSecondsRealtime(0.5f);
            Check(glyphSamples.Count == 4 && glyphSamples.Values.All(v => v.Count > 1), "wave shake rainbow bounce each change rendered glyph geometry or tint across frames");
            label.PostProcessTextVertices -= ObserveGlyphs;
            View.TextEventTriggered -= OnEvent;
            InputSystem.RemoveDevice(keyboard);
            Controller.EndDialogue();
            File.WriteAllLines("ValidationResults/runtime-checks.txt", Checks);
            Done = true;
            Debug.Log("SANDBOX RUNTIME COMPLETE: " + Checks.Count + " checks");
        }
        private void OnEvent(string id) { events++; Debug.Log("SANDBOX EVENT: " + id); }
        private void ObserveGlyphs(TextElement.GlyphsEnumerable glyphs)
        {
            var seen = new HashSet<string>();
            foreach (var glyph in glyphs)
            {
                if (string.IsNullOrEmpty(glyph.linkID) || !seen.Add(glyph.linkID)) continue;
                if (!glyphSamples.TryGetValue(glyph.linkID, out var values)) glyphSamples[glyph.linkID] = values = new HashSet<string>();
                var vertex = glyph.vertices[0];
                values.Add(vertex.position.ToString("F3") + vertex.tint.ToString());
            }
        }
    }
}
