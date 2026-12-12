using System.Xml.Linq;
using Assets.Scripts.Flight.UI.Panels;
using Assets.Scripts.Multiplayer.Lobbies;
using Assets.Scripts.UI.Dialogs;
using HarmonyLib;
using Jundroo.Juicy.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace SP2MultiplayerTranslator
{
    [HarmonyPatch(typeof(MultiplayerSettingsPanelScript), "UpdateFromSteamLobbyData")]
    internal static class SettingsUpdated
    {
        private static void Postfix(MultiplayerSettingsPanelScript __instance, bool skipOnServer, bool ____isServer,
            SteamLobbyManager ____steamLobby, TextWidget ____serverNameTextWidget, InputWidget ____serverDescriptionWidget)
        {
            if (____steamLobby == null || (skipOnServer && (____isServer || __instance.Flyout?.IsOpen != true))) return;
            var name = ____serverNameTextWidget;
            var description = ____serverDescriptionWidget;
            var sidebar = __instance.GetComponent<SidebarTranslation>();
            if (sidebar == null)
            {
                sidebar = __instance.gameObject.AddComponent<SidebarTranslation>();
                sidebar.Initialize(__instance.Widget, name, description, ____isServer);
            }
            // The game has just restored both fields from the lobby, even on unrelated updates.
            TranslationLine.Bind(name, Area.Names, name.Text, name.Text);
            sidebar.BindDescription(description.Text, force: !skipOnServer);
        }
    }

    internal sealed class SidebarTranslation : MonoBehaviour
    {
        private InputWidget editor;
        private ScrollViewWidget preview;
        private TextWidget label;
        private string description;

        internal void Initialize(Widget owner, TextWidget name, InputWidget input, bool host)
        {
            editor = input;
            // The game saves the host's input on end-edit. Keep translated text in a separate read-only view.
            preview = (ScrollViewWidget)owner.Context.CreateWidget(XElement.Parse(
                @"<ScrollView anchor='Stretch' margin-right='32'>
                    <VerticalLayout class='vertical-layout' pivot='0.5 1' padding-top='8' padding-bottom='8'>
                      <Text alignment='TopLeft' wordWrapping='true' />
                    </VerticalLayout>
                  </ScrollView>"), input.Parent, owner.Stylesheet);
            var background = preview.gameObject.AddComponent<Image>();
            background.sprite = input.Background.sprite;
            background.type = input.Background.type;
            background.color = input.Background.color;
            background.raycastTarget = false;
            label = preview.GetComponentInChildren<TextWidget>(true);
            label.TextMeshPro.fontSize = input.TextMeshPro.fontSize;
            if (host) editor.OnEndEdit += OnEndEdit;

            // Put the switches beside the fields so the game's disabled style cannot block guest clicks.
            name.SetStyle("margin-right", "32");
            input.SetStyle("margin-right", "32");
            // Leave vertical room for fallback glyphs in the 28-unit, single-line ellipsis field.
            name.SetStyle("padding-top", "-4");
            name.SetStyle("padding-bottom", "-4");
            TranslationUI.Switch(owner, name.Parent.Rect, Area.Names, new Vector2(1, .5f), new Vector2(-13, 0), 26);
            TranslationUI.Switch(owner, input.Parent.Rect, Area.Description, Vector2.one, new Vector2(-13, -14), 26);
        }

        internal void BindDescription(string text, bool force)
        {
            if (!force && description == text) return;
            description = text;
            TranslationLine.Bind(label, Area.Description, text, "", displayChanged: ShowPreview);
        }

        private void ShowPreview(bool translated)
        {
            bool show = translated && !editor.Input.isFocused && editor.Text == description;
            editor.Visible = !show;
            preview.Visible = show;
            if (show)
            {
                preview.ScrollRect.StopMovement();
                preview.ScrollRect.verticalNormalizedPosition = 1;
            }
        }

        private void OnEndEdit(InputWidget input)
        {
            if (string.IsNullOrWhiteSpace(CreateServerDialogScript.ValidateServerDescription(input.Text)))
                BindDescription(input.Text, force: true);
        }

        private void OnDestroy()
        {
            if (editor != null) editor.OnEndEdit -= OnEndEdit;
        }
    }
}
