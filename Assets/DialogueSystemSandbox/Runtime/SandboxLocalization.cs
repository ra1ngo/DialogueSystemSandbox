using System.Collections.Generic;
using DialogueSystem;

namespace DialogueSandbox
{
    public sealed class SandboxLocalization : IDialogueLocalization
    {
        public readonly Dictionary<string, string> Strings = new Dictionary<string, string>
        {
            ["speaker"] = "Sandbox guide",
            ["intro"] = "DialogueSystem Sandbox — Enter / Space: submit; Escape: cancel; R: restart. [page]This is an explicit second page.",
            ["typing"] = "Hello... [pause=0.5]Paused. [speed=60]Faster text.[/speed] [instant]Instant segment.[/instant] [wait]Continued after wait. [event=sandbox-demo]",
            ["effects"] = "[format=b]Bold[/format] [format=i]Italic[/format] [style=warning]Warning style[/style]\n[effect=wave]Wave motion[/effect] [effect=shake]Shake motion[/effect]\n[effect=rainbow]Rainbow colors[/effect] [effect=bounce]Bounce motion[/effect]",
            ["system"] = "System presentation: instant text, top position, no speaker.",
            ["fallback"] = "Unknown presentation falls back to standard. End of demonstration."
        };
        public SandboxLocalization()
        {
            var words = new List<string>();
            for (int i = 0; i < 100; i++) words.Add("word" + i.ToString("D3"));
            Strings["long"] = "[style=warning]" + string.Join(" ", words) + "[/style]";
        }
        public string Get(string key) => Strings.TryGetValue(key, out var text) ? text : "Missing: " + key;
    }
}
