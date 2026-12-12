using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace SP2MultiplayerTranslator
{
    internal static class TranslationFonts
    {
        private static readonly Dictionary<TMP_FontAsset, TMP_FontAsset> roots = new Dictionary<TMP_FontAsset, TMP_FontAsset>();
        private static readonly List<TMP_FontAsset> owned = new List<TMP_FontAsset>();

        internal static TMP_FontAsset ForText(TMP_FontAsset native, string text)
        {
            if (native == null || text == null) return native;
            foreach (char c in text)
            {
                bool thai = c >= '\u0E01' && c <= '\u0E5B';
                bool hangul = (c >= '\uAC00' && c <= '\uD7FF') || (c >= '\u1100' && c <= '\u11FF')
                    || (c >= '\u3130' && c <= '\u318F') || (c >= '\uA960' && c <= '\uA97F');
                if (!(thai || hangul) || native.HasCharacter(c, true, true)) continue;
                if (roots.TryGetValue(native, out var root)) return root;
                var korean = SystemFace('한', "Malgun Gothic", "Noto Sans CJK KR", "Apple SD Gothic Neo");
                var thaiFace = SystemFace('ไ', "Leelawadee UI", "Tahoma", "Noto Sans Thai", "Thonburi");
                root = korean ?? thaiFace ?? native;
                if (root != native)
                {
                    root.fallbackFontAssetTable = new List<TMP_FontAsset> { native };
                    if (thaiFace != null && thaiFace != root) root.fallbackFontAssetTable.Add(thaiFace);
                }
                roots.Add(native, root);
                return root;
            }
            return native;
        }

        private static TMP_FontAsset SystemFace(char sample, params string[] families)
        {
            foreach (string family in families)
            {
                var asset = TMP_FontAsset.CreateFontAsset(family, "Regular", 60);
                if (asset == null) continue;
                if (!asset.HasCharacter(sample, false, true)) { Object.Destroy(asset); continue; }
                asset.name = "SP2 Translator " + family;
                asset.hideFlags = HideFlags.DontSave;
                owned.Add(asset);
                return asset;
            }
            return null;
        }

        internal static string ReadableName(TMP_FontAsset font, string code, string name)
        {
            foreach (char c in name)
                if (!char.IsWhiteSpace(c) && (font == null || !font.HasCharacter(c, true, true)))
                {
                    try { return CultureInfo.GetCultureInfo(code).EnglishName; }
                    catch (CultureNotFoundException) { return code; }
                }
            return name;
        }

        internal static void Release()
        {
            foreach (var asset in owned) if (asset != null) Object.Destroy(asset);
            owned.Clear();
            roots.Clear();
        }
    }
}
