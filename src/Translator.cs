using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Assets.Scripts.Multiplayer;
using Jundroo.Juicy.Widgets;

namespace SP2MultiplayerTranslator
{
    internal enum Area { Names, Description, Chat }

    [BepInPlugin(Id, "SP2 Multiplayer Translator", "0.1.3")]
    [BepInDependency(NativeChineseFont.StandaloneId, BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Translator : BaseUnityPlugin
    {
        internal const string Id = "sp2.multiplayer.translator";
        internal static Translator Instance;
        internal ConfigEntry<string> Target;
        internal TranslationService Service;
        private readonly ConfigEntry<bool>[] switches = new ConfigEntry<bool>[3];
        private readonly HashSet<TranslationLine> lines = new HashSet<TranslationLine>();
        private readonly HashSet<AreaSwitch> controls = new HashSet<AreaSwitch>();
        private readonly ConditionalWeakTable<ChatMessages.ChatMessage, Choice> choices =
            new ConditionalWeakTable<ChatMessages.ChatMessage, Choice>();
        private Harmony harmony;
        private GameObject picker;
        private Widget pickerOwner;
        internal bool Configured => !string.IsNullOrWhiteSpace(Target.Value);
        internal bool Enabled(Area area) => switches[(int)area].Value;
        internal Choice ForMessage(ChatMessages.ChatMessage message) => choices.GetOrCreateValue(message);

        private void Awake()
        {
            Instance = this;
            Target = Config.Bind("Display", "TargetLanguage", "", "Google target language code. Select a language in the multiplayer UI to enable translation.");
            foreach (Area area in Enum.GetValues(typeof(Area)))
                switches[(int)area] = Config.Bind("Display", area.ToString(), true, "Automatically translate this part of the multiplayer UI.");
            Service = gameObject.AddComponent<TranslationService>();
            NativeChineseFont.Initialize(Config, Logger);
            harmony = new Harmony(Id);
            harmony.PatchAll(typeof(Translator).Assembly);
            Logger.LogInfo($"Loaded {Info.Metadata.Version}. Multiplayer browser, settings panel and chat hooks installed.");
        }

        internal void Register(TranslationLine line) => lines.Add(line);
        internal void Unregister(TranslationLine line) => lines.Remove(line);
        internal void Register(AreaSwitch control) => controls.Add(control);
        internal void Unregister(AreaSwitch control) => controls.Remove(control);

        internal void Toggle(Area area, Widget owner)
        {
            if (!Configured) { PickLanguage(owner); return; }
            switches[(int)area].Value = !Enabled(area);
            Refresh(area);
        }

        internal void Refresh(Area? area = null, Choice choice = null)
        {
            foreach (var line in lines.ToArray())
                if (line != null && (!area.HasValue || line.Area == area) && (choice == null || line.Choice == choice))
                    line.Refresh();
            foreach (var control in controls)
                if (control != null) control.Paint();
        }

        internal void PickLanguage(Widget owner)
        {
            if (owner == null || picker != null) return;
            pickerOwner = owner;
            picker = TranslationUI.LanguagePicker(owner, Target.Value, code =>
            {
                ClosePicker();
                if (code == null) return;
                Target.Value = code;
                Refresh();
            });
        }

        private void OnEnable() => NativeChineseFont.Enable();
        private void OnDisable() => NativeChineseFont.Disable();

        private void Update()
        {
            NativeChineseFont.Update();
            if (picker != null && (pickerOwner == null || !pickerOwner.gameObject.activeInHierarchy || Input.GetKeyDown(KeyCode.Escape)))
                ClosePicker();
        }

        private void ClosePicker()
        {
            if (picker != null) { picker.SetActive(false); Destroy(picker); }
            picker = null;
            pickerOwner = null;
        }

        private void OnDestroy()
        {
            NativeChineseFont.Disable();
            ClosePicker();
            harmony?.UnpatchSelf();
            if (Service != null) Destroy(Service);
            TranslationFonts.Release();
            Instance = null;
        }
    }

    internal sealed class Choice
    {
        public Choice() { }
        internal bool? Manual;
    }
}
