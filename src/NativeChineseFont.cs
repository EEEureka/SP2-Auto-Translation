using System;
using System.Collections.Generic;
using System.Threading;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SP2MultiplayerTranslator
{
    // Port of SP2 Chat Font Fix 0.2.0. Only one plugin should own the native atlas switch.
    [HarmonyPatch(typeof(TMP_FontAsset), nameof(TMP_FontAsset.ReadFontAssetDefinition))]
    internal static class NativeChineseFont
    {
        internal const string StandaloneId = "local.sp2.chatfontfix";
        private static readonly List<WeakReference> changed = new List<WeakReference>();
        private static ConfigEntry<bool> expand;
        private static ManualLogSource log;
        private static int mainThread;
        private static bool running, refreshPending;

        internal static void Initialize(ConfigFile config, ManualLogSource logger)
        {
            log = logger;
            mainThread = Thread.CurrentThread.ManagedThreadId;
            if (Chainloader.PluginInfos.TryGetValue(StandaloneId, out var plugin) &&
                plugin.Instance != null && plugin.Metadata.Version >= new Version(0, 2, 0))
            {
                expand = null;
                log.LogInfo("SP2 Chat Font Fix manages the native Chinese font. Skipping the built-in atlas patch.");
                return;
            }
            expand = config.Bind("Fonts", "ExpandChineseAtlas", true,
                "Allow the game's dynamic Noto Sans SC font to add pages as needed. Existing pages remain in use when disabled.");
        }

        [HarmonyPrepare]
        private static bool Prepare() => expand != null;

        internal static void Enable()
        {
            if (expand == null) return;
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (expand.Value) Start();
        }

        private static void Start()
        {
            running = true;
            Scan();
        }

        internal static void Disable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Restore();
        }

        private static void Restore()
        {
            running = refreshPending = false;
            foreach (var reference in changed)
            {
                var font = reference.Target as TMP_FontAsset;
                if (Matches(font)) font.isMultiAtlasTexturesEnabled = false;
            }
            changed.Clear();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (running) Scan();
        }

        private static void Scan()
        {
            foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>()) TryEnable(font);
        }

        private static bool Matches(TMP_FontAsset font) =>
            font != null && font.name == "NotoSansSC-VariableFont_wght SDF" &&
            font.atlasPopulationMode == AtlasPopulationMode.Dynamic &&
            font.sourceFontFile != null && font.sourceFontFile.name == "NotoSansSC-VariableFont_wght" &&
            font.faceInfo.familyName == "Noto Sans SC";

        [HarmonyPrefix]
        private static void Prefix(TMP_FontAsset __instance)
        {
            // This also catches new assets and rebuilt lookup tables between scene loads.
            if (running && Thread.CurrentThread.ManagedThreadId == mainThread) TryEnable(__instance);
        }

        private static void TryEnable(TMP_FontAsset font)
        {
            if (!Matches(font) || font.isMultiAtlasTexturesEnabled) return;
            bool tracked = false;
            for (int i = changed.Count - 1; i >= 0; --i)
            {
                var current = changed[i].Target as TMP_FontAsset;
                if (current == null) changed.RemoveAt(i);
                else if (current == font) tracked = true;
            }
            if (!tracked) changed.Add(new WeakReference(font));
            font.isMultiAtlasTexturesEnabled = true;
            refreshPending = true;
            log.LogInfo($"Enabled on-demand atlas pages for {font.name} ({font.atlasWidth}x{font.atlasHeight}).");
        }

        internal static void Update()
        {
            if (expand == null) return;
            // Read configuration on Unity's main thread. Never rebuild text in a font-load callback.
            if (running != expand.Value)
            {
                if (expand.Value) Start();
                else Restore();
            }
            if (!refreshPending) return;
            refreshPending = false;
            var visited = new HashSet<TMP_FontAsset>();
            foreach (var text in Resources.FindObjectsOfTypeAll<TMP_Text>())
            {
                if (text == null || !text.isActiveAndEnabled) continue;
                visited.Clear();
                if (!UsesChineseFont(text.font, visited)) continue;
                text.havePropertiesChanged = true;
                text.SetAllDirty();
            }
        }

        private static bool UsesChineseFont(TMP_FontAsset font, HashSet<TMP_FontAsset> visited)
        {
            if (font == null || !visited.Add(font)) return false;
            if (Matches(font)) return true;
            if (font.fallbackFontAssetTable != null)
                foreach (var fallback in font.fallbackFontAssetTable)
                    if (UsesChineseFont(fallback, visited)) return true;
            return false;
        }
    }
}
