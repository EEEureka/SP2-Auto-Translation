using System;
using System.Text.RegularExpressions;
using Jundroo.Juicy.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SP2MultiplayerTranslator
{
    // Use strokes for both symbols so the controls do not depend on installed language fonts.
    internal sealed class TranslationIcon : MaskableGraphic
    {
        internal bool Globe;
        private bool filled;
        internal void SetFilled(bool value) { if (filled != value) { filled = value; SetVerticesDirty(); } }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Color ink = filled ? new Color(.045f, .12f, .15f) : Color.white;
            Color border = filled ? new Color(.54f, .88f, .98f) : new Color(.78f, .87f, .9f);
            Quad(vh, 0, 0, 1, 1, border);
            Quad(vh, .055f, .055f, .945f, .945f, filled ? border : new Color(.10f, .14f, .17f));
            if (Globe)
            {
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12;
                    foreach (float radius in new[] { .34f, .15f })
                        Stroke(vh, .5f + radius * Mathf.Cos(a), .5f + .34f * Mathf.Sin(a),
                            .5f + radius * Mathf.Cos(b), .5f + .34f * Mathf.Sin(b), ink);
                }
                Stroke(vh, .17f, .5f, .83f, .5f, ink);
                return;
            }
            Stroke(vh, .30f, .83f, .34f, .74f, ink);
            Stroke(vh, .12f, .70f, .59f, .70f, ink);
            Stroke(vh, .48f, .69f, .37f, .48f, ink);
            Stroke(vh, .37f, .48f, .14f, .32f, ink);
            Stroke(vh, .23f, .63f, .33f, .49f, ink);
            Stroke(vh, .33f, .49f, .49f, .37f, ink);
            Stroke(vh, .46f, .17f, .66f, .67f, ink);
            Stroke(vh, .66f, .67f, .88f, .17f, ink);
            Stroke(vh, .54f, .34f, .80f, .34f, ink);
        }

        private void Quad(VertexHelper vh, float left, float bottom, float right, float top, Color c) =>
            Face(vh, new Vector2(left,bottom), new Vector2(left,top), new Vector2(right,top), new Vector2(right,bottom), c);
        private void Stroke(VertexHelper vh, float x, float y, float xx, float yy, Color c)
        {
            Vector2 a = new Vector2(x,y), b = new Vector2(xx,yy);
            Vector2 n = new Vector2(y-yy,xx-x).normalized * .033f;
            Face(vh, a-n, a+n, b+n, b-n, c);
        }
        private void Face(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int i = vh.currentVertCount;
            var r = rectTransform.rect;
            foreach (var p in new[] { a,b,c,d })
                vh.AddVert(r.min + Vector2.Scale(r.size, p), tint * color, Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);
            vh.AddTriangle(i,i+2,i+3);
        }
    }

    internal sealed class AreaSwitch : MonoBehaviour
    {
        internal Area Area;
        internal TranslationIcon Icon;
        internal void Paint() => Icon.SetFilled(Translator.Instance.Configured && Translator.Instance.Enabled(Area));
        private void OnDestroy()
        {
            if (Translator.Instance != null) Translator.Instance.Unregister(this);
        }
    }

    internal sealed class ServiceNotice : MonoBehaviour
    {
        internal TextMeshProUGUI Text;
        private void Update()
        {
            var app = Translator.Instance;
            bool visible = app != null && app.Configured && app.Service.CoolingDown;
            if (Text.enabled != visible)
            {
                if (visible)
                {
                    string notice = app.Target.Value.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
                        ? "翻译暂不可用，显示原文" : "Translation unavailable · showing original";
                    TranslationFonts.EnsureGlyphs(Text.font, notice);
                    Text.text = notice;
                }
                Text.enabled = visible;
            }
        }
    }

    internal static class TranslationUI
    {
        private static readonly string[,] Languages = {
            {"zh-CN","简体中文"},{"zh-TW","繁體中文"},{"en","English"},{"ja","日本語"},
            {"ko","한국어"},{"es","Español"},{"fr","Français"},{"de","Deutsch"},
            {"ru","Русский"},{"pt","Português"},{"it","Italiano"},{"uk","Українська"},
            {"pl","Polski"},{"nl","Nederlands"},{"tr","Türkçe"},{"vi","Tiếng Việt"},
            {"id","Indonesia"},{"ms","Melayu"},{"th","ไทย"},{"sv","Svenska"},
            {"fi","Suomi"},{"da","Dansk"},{"cs","Čeština"},{"ro","Română"}
        };

        internal static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            return rect;
        }

        internal static TranslationIcon Icon(RectTransform parent, Vector2 anchor, Vector2 offset, float size, bool globe, Action clicked)
        {
            var rect = Box(parent, globe ? "SP2TL.Language" : "SP2TL.Translate", anchor, offset, new Vector2(size,size));
            var icon = rect.gameObject.AddComponent<TranslationIcon>();
            icon.Globe = globe;
            Button(rect, icon, clicked);
            return icon;
        }

        internal static void Switch(Widget owner, RectTransform parent, Area area, Vector2 anchor, Vector2 offset, float size = 32)
        {
            var app = Translator.Instance;
            var icon = Icon(parent, anchor, offset, size, false, () => app.Toggle(area, owner));
            var control = icon.gameObject.AddComponent<AreaSwitch>();
            control.Area = area;
            control.Icon = icon;
            app.Register(control);
            control.Paint();
        }

        internal static void Notice(Widget owner, RectTransform parent, Vector2 anchor, Vector2 offset, float width)
        {
            var rect = Box(parent, "SP2TL.Status", anchor, offset, new Vector2(width,28));
            var text = Label(rect, Font(owner), "", 15);
            text.enabled = false;
            rect.gameObject.AddComponent<ServiceNotice>().Text = text;
        }

        private static void Button(RectTransform rect, Graphic graphic, Action clicked)
        {
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => clicked());
        }

        private static TMP_FontAsset Font(Widget owner) =>
            owner.GetComponentInChildren<TextMeshProUGUI>(true)?.font ?? TMP_Settings.defaultFontAsset;

        private static TextMeshProUGUI Label(RectTransform rect, TMP_FontAsset font, string value, float size)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.richText = false;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.color = Color.white;
            return text;
        }

        internal static GameObject LanguagePicker(Widget owner, string current, Action<string> select)
        {
            var canvas = owner.GetComponentInParent<Canvas>()?.rootCanvas;
            if (canvas == null) return null;
            var font = Font(owner);
            var middle = new Vector2(.5f,.5f);
            var shade = Box(canvas.transform, "SP2TL.LanguagePicker", middle, Vector2.zero, Vector2.zero);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            var shadeImage = shade.gameObject.AddComponent<Image>();
            shadeImage.color = new Color(0,0,0,.65f);
            Button(shade, shadeImage, () => select(null));
            var panel = Box(shade, "Panel", middle, Vector2.zero, new Vector2(560,370));
            panel.gameObject.AddComponent<Image>().color = new Color(.09f,.12f,.15f);
            // Intercept clicks in the gaps so only clicks on the backdrop dismiss the picker.
            Button(panel, panel.GetComponent<Image>(), () => {});
            Label(Box(panel, "Title", middle, new Vector2(0,151), new Vector2(540,32)),
                font, "Select Your Local Language", 23);
            for (int i = 0; i < Languages.GetLength(0); i++)
            {
                string code = Languages[i,0];
                var cell = Box(panel, code, middle, new Vector2(-198 + 132*(i%4), 101 - 42*(i/4)), new Vector2(124,36));
                var image = cell.gameObject.AddComponent<Image>();
                image.color = code == current ? new Color(.1f,.45f,.54f) : new Color(.18f,.24f,.29f);
                var name = Languages[i,1];
                Label(Box(cell, "Name", middle, Vector2.zero, cell.sizeDelta), font,
                    TranslationFonts.ReadableName(font, code, name), 18);
                Button(cell, image, () => select(code));
            }
            var field = Box(panel, "CustomLanguage", middle, new Vector2(-60,-153), new Vector2(400,36));
            var background = field.gameObject.AddComponent<Image>();
            background.color = new Color(.14f,.18f,.22f);
            var input = field.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = background;
            var viewport = Box(field, "Viewport", middle, Vector2.zero, new Vector2(390,36));
            input.textViewport = viewport;
            input.textComponent = Label(Box(viewport, "Text", middle, Vector2.zero, viewport.sizeDelta), font, "", 16);
            const string hint = "其他语言代码 / Other language code (e.g. hu)";
            TranslationFonts.EnsureGlyphs(font, hint);
            input.placeholder = Label(Box(viewport, "Hint", middle, Vector2.zero, viewport.sizeDelta), font, hint, 15);
            input.characterLimit = 24;
            var apply = Box(panel, "ApplyCode", middle, new Vector2(207,-153), new Vector2(110,36));
            var applyImage = apply.gameObject.AddComponent<Image>();
            applyImage.color = new Color(.18f,.24f,.29f);
            Label(Box(apply, "OK", middle, Vector2.zero, apply.sizeDelta), font, "OK", 16);
            Button(apply, applyImage, () =>
            {
                var code = input.text.Trim();
                if (Regex.IsMatch(code, @"^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})*$")) select(code);
                else { background.color = new Color(.45f,.18f,.15f); input.ActivateInputField(); }
            });
            return shade.gameObject;
        }
    }
}
