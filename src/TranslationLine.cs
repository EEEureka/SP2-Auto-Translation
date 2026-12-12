using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Jundroo.Juicy.Widgets;
using UnityEngine;

namespace SP2MultiplayerTranslator
{
    // Keep game-generated links and URLs in the local display, outside translation requests.
    internal sealed class Fragment
    {
        private static readonly Regex Protected = new Regex(
            @"<color=#[a-f0-9]+><link=[^>]+>[^<]*</link></color>|\[\[link removed\]\]|(?:https?://|www\.)[^\s<>]+",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        internal string Text;
        internal bool Translate;

        internal static List<Fragment> Split(string source, bool chat)
        {
            var parts = new List<Fragment>();
            int start = 0;
            foreach (Match protectedText in Protected.Matches(source))
            {
                AddText(parts, source.Substring(start, protectedText.Index - start), chat);
                parts.Add(new Fragment { Text = protectedText.Value });
                start = protectedText.Index + protectedText.Length;
            }
            AddText(parts, source.Substring(start), chat);
            return parts;
        }

        private static void AddText(List<Fragment> parts, string text, bool chat)
        {
            if (chat) text = text.Replace(@"\[", "[").Replace(@"\]", "]");
            for (int pos = 0; pos < text.Length;)
            {
                int count = Math.Min(480, text.Length - pos);
                if (pos + count < text.Length)
                {
                    if (char.IsHighSurrogate(text[pos + count - 1])) count--;
                    for (int i = count - 1; i > count / 2; i--)
                        if (char.IsWhiteSpace(text[pos + i])) { count = i + 1; break; }
                }
                string chunk = text.Substring(pos, count);
                pos += count;
                if (string.IsNullOrWhiteSpace(chunk)) { parts.Add(new Fragment { Text = chunk }); continue; }
                string trimmed = chunk.Trim();
                int offset = chunk.IndexOf(trimmed, StringComparison.Ordinal);
                if (offset > 0) parts.Add(new Fragment { Text = chunk.Substring(0, offset) });
                bool translate = trimmed.Any(char.IsLetter) || trimmed.Any(char.IsHighSurrogate);
                parts.Add(new Fragment { Text = translate ? trimmed : Safe(trimmed, chat), Translate = translate });
                int end = offset + trimmed.Length;
                if (end < chunk.Length) parts.Add(new Fragment { Text = chunk.Substring(end) });
            }
        }

        internal static string Safe(string text, bool rich)
        {
            text = text.Replace("<", "＜").Replace(">", "＞");
            return rich ? text.Replace("[", @"\[").Replace("]", @"\]") : text;
        }
    }

    internal sealed class TranslationLine : MonoBehaviour
    {
        internal Area Area;
        internal Choice Choice;
        private TextWidget label;
        private TMPro.TMP_FontAsset nativeFont;
        private string source, original;
        private Func<string, string> format;
        private Action<bool> displayChanged;
        private int version;
        private bool showing, waiting;
        private TranslationIcon icon;

        internal static TranslationLine Bind(TextWidget label, Area area, string source, string original,
            Func<string, string> format = null, Choice choice = null, Action<bool> displayChanged = null)
        {
            var line = label.GetComponent<TranslationLine>() ?? label.gameObject.AddComponent<TranslationLine>();
            if (line.label == null) line.nativeFont = label.TextMeshPro.font;
            line.label = label;
            line.Area = area;
            line.Choice = choice;
            line.source = source;
            line.original = original;
            line.format = format;
            line.displayChanged = displayChanged;
            Translator.Instance.Register(line);
            line.Refresh();
            return line;
        }

        internal void AddMessageIcon(Widget owner)
        {
            if (icon != null) return;
            var tmp = label.TextMeshPro;
            var margin = tmp.margin;
            margin.x += 32;
            tmp.margin = margin;
            icon = TranslationUI.Icon(label.Rect, new Vector2(0, 1), new Vector2(14, -13), 25, false, () =>
            {
                var app = Translator.Instance;
                if (!app.Configured) { app.PickLanguage(owner); return; }
                Choice.Manual = !(showing || waiting);
                app.Refresh(Area.Chat, Choice);
            });
            icon.SetFilled(showing);
        }

        internal void Refresh()
        {
            int ticket = ++version;
            var app = Translator.Instance;
            waiting = false;
            Paint(original, false);
            if (!app.Configured || string.IsNullOrWhiteSpace(source) || !(Choice?.Manual ?? app.Enabled(Area))) return;
            var parts = Fragment.Split(source, Area == Area.Chat);
            int remaining = parts.Count(p => p.Translate);
            if (remaining == 0) return;
            waiting = true;
            Func<bool> live = () => this != null && label != null && ticket == version;
            foreach (var part in parts.Where(p => p.Translate))
            {
                if (!waiting) break;
                app.Service.Request(app.Target.Value, part.Text, Area, live, result =>
                {
                    if (!waiting) return;
                    if (result == null) { waiting = false; return; }
                    part.Text = Fragment.Safe(result, Area != Area.Names);
                    if (--remaining == 0)
                    {
                        waiting = false;
                        string text = string.Concat(parts.Select(p => p.Text));
                        Paint(format == null ? text : format(text), true);
                    }
                });
            }
        }

        private void Paint(string value, bool translated)
        {
            var font = TranslationFonts.ForText(nativeFont, value);
            if (font != null && label.TextMeshPro.font != font) label.TextMeshPro.font = font;
            if (Area == Area.Names) label.Text = value;
            else label.RichText = value;
            showing = translated;
            displayChanged?.Invoke(translated);
            if (icon != null) icon.SetFilled(translated);
        }

        private void OnDestroy()
        {
            version++;
            if (Translator.Instance != null) Translator.Instance.Unregister(this);
        }
    }
}
