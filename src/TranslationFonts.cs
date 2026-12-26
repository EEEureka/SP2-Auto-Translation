using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace SP2MultiplayerTranslator
{
    internal static class TranslationFonts
    {
        // Probe only likely families. Allocate an atlas only when a face contains a missing glyph.
        private static readonly string[] Korean = { "Malgun Gothic", "Noto Sans CJK KR", "Noto Sans KR", "Gulim" };
        private static readonly string[] Thai = { "Leelawadee UI", "Tahoma", "Noto Sans Thai", "Leelawadee" };
        private static readonly string[] Japanese = { "Yu Gothic", "Meiryo", "MS Gothic", "Noto Sans CJK JP" };
        private static readonly string[] Han = { "Microsoft YaHei", "Microsoft JhengHei", "SimSun", "MingLiU", "Yu Gothic", "Noto Sans CJK SC" };
        private static readonly string[] ExtendedHan = { "SimSun-ExtB", "MingLiU-ExtB", "SimSun-ExtG" };
        private static readonly string[] Indic = { "Nirmala UI", "Mangal", "Noto Sans Devanagari" };
        private static readonly string[] SoutheastAsian = { "Leelawadee UI", "Myanmar Text", "Noto Sans Lao", "Noto Sans Khmer" };
        private static readonly string[] General = { "Segoe UI", "Arial", "Tahoma", "Noto Sans", "Segoe UI Symbol", "Segoe UI Historic" };
        private static readonly Dictionary<string, TMP_FontAsset> owned = new Dictionary<string, TMP_FontAsset>();
        private static readonly HashSet<string> missingFamilies = new HashSet<string>();
        private static readonly HashSet<uint> unavailable = new HashSet<uint>();
        private static List<TMP_FontAsset> fallbacks;
        private static bool reportedFailure;

        private static string[] Candidates(uint c)
        {
            if ((c >= 0xAC00 && c <= 0xD7FF) || (c >= 0x1100 && c <= 0x11FF) ||
                (c >= 0x3130 && c <= 0x318F) || (c >= 0xA960 && c <= 0xA97F)) return Korean;
            if (c >= 0x0E00 && c <= 0x0E7F) return Thai;
            if ((c >= 0x3040 && c <= 0x30FF) || (c >= 0x31F0 && c <= 0x31FF) ||
                (c >= 0xFF61 && c <= 0xFF9F)) return Japanese;
            if ((c >= 0x2E80 && c <= 0x9FFF) || (c >= 0xF900 && c <= 0xFAFF) ||
                (c >= 0xFF00 && c <= 0xFFEF)) return Han;
            if (c >= 0x20000 && c <= 0x323AF) return ExtendedHan;
            if (c >= 0x0900 && c <= 0x0DFF) return Indic;
            if ((c >= 0x0E80 && c <= 0x0EFF) || (c >= 0x1000 && c <= 0x109F) ||
                (c >= 0x1780 && c <= 0x17FF)) return SoutheastAsian;
            return General;
        }

        internal static void EnsureGlyphs(TMP_FontAsset native, string text)
        {
            TryPrepare(native, text, false);
        }

        private static bool TryPrepare(TMP_FontAsset native, string text, bool verify)
        {
            if (native == null || string.IsNullOrEmpty(text)) return false;
            try
            {
                if (native.HasCharacters(text, out uint[] missing, true, true)) return true;
                if (missing != null) Supplement(missing);
                return verify && native.HasCharacters(text, out uint[] _, true, true);
            }
            catch (System.Exception ex)
            {
                if (!reportedFailure)
                {
                    reportedFailure = true;
                    Debug.LogWarning("[SP2 Translator] Font lookup failed (" + ex.GetType().Name + "). Keeping the game's font.");
                }
                return false;
            }
        }

        // Private-use characters can be game icons. An unrelated system font might map them to other symbols.
        private static bool IsTextGlyph(uint c) =>
            c >= 0x80 && !(c >= 0xD800 && c <= 0xF8FF) && c < 0xF0000 &&
            !(c >= 0xFE00 && c <= 0xFE0F) && !(c >= 0xE0100 && c <= 0xE01EF) &&
            !(c >= 0x200B && c <= 0x200F);

        private static void Supplement(uint[] missing)
        {
            var pending = new HashSet<uint>();
            var scripts = new HashSet<string[]>();
            foreach (uint c in missing)
            {
                if (!IsTextGlyph(c) || unavailable.Contains(c) || !pending.Add(c)) continue;
                var families = Candidates(c);
                if (families != General) scripts.Add(families);
            }
            if (pending.Count == 0) return;
            foreach (var families in scripts) AddFallbacks(families, pending);
            AddFallbacks(General, pending);
            unavailable.UnionWith(pending);
        }

        private static void AddFallbacks(string[] families, HashSet<uint> pending)
        {
            // Probe a whole line with each face once, even when it contains hundreds of unknown glyphs.
            foreach (var family in families)
            {
                if (pending.Count == 0) return;
                if (missingFamilies.Contains(family)) continue;
                owned.TryGetValue(family, out var asset);
                if (asset != null && TMP_Settings.fallbackFontAssets?.Contains(asset) == true) continue;
                if (FontEngine.LoadFontFace(family, "Regular", 60) != FontEngineError.Success)
                {
                    missingFamilies.Add(family);
                    continue;
                }
                var supported = new List<uint>();
                foreach (var c in pending)
                    if (FontEngine.TryGetGlyphIndex(c, out uint index) && index != 0) supported.Add(c);
                if (supported.Count == 0) continue;
                if (asset == null)
                {
                    asset = TMP_FontAsset.CreateFontAsset(family, "Regular", 60);
                    if (asset == null) continue;
                    asset.name = "SP2 Translator " + family;
                    asset.hideFlags = HideFlags.DontSave;
                    asset.isMultiAtlasTexturesEnabled = true;
                    owned[family] = asset;
                }
                // Keep the original bindings and let TMP draw native characters first, including in mixed text.
                fallbacks = TMP_Settings.fallbackFontAssets ?? (TMP_Settings.fallbackFontAssets = new List<TMP_FontAsset>());
                int empty = fallbacks.FindIndex(f => f == null);
                fallbacks.Insert(empty < 0 ? fallbacks.Count : empty, asset);
                pending.ExceptWith(supported);
            }
        }

        internal static string ReadableName(TMP_FontAsset font, string code, string name)
        {
            if (TryPrepare(font, name, true)) return name;
            try { return CultureInfo.GetCultureInfo(code).EnglishName; }
            catch (CultureNotFoundException) { return code; }
        }

        internal static void Release()
        {
            var current = fallbacks != null && TMP_Settings.instance != null ? TMP_Settings.fallbackFontAssets : null;
            foreach (var asset in owned.Values)
            {
                fallbacks?.Remove(asset);
                if (current != fallbacks) current?.Remove(asset);
                if (asset != null) Object.Destroy(asset);
            }
            fallbacks = null;
            owned.Clear();
            missingFamilies.Clear();
            unavailable.Clear();
            reportedFailure = false;
        }
    }
}
