using System;
using SPGame = Assets.Scripts.Game;
using Assets.Scripts.Flight.UI;
using Assets.Scripts.Multiplayer;
using Assets.Scripts.Multiplayer.Lobbies;
using Assets.Scripts.UI.Controls;
using Assets.Scripts.UI.Dialogs;
using HarmonyLib;
using Jundroo.Common.Utils;
using Jundroo.Juicy.Widgets;
using UnityEngine;

namespace SP2MultiplayerTranslator
{
    [HarmonyPatch(typeof(ServerBrowserDialogScript), "OnWidgetInitialized")]
    internal static class BrowserOpened
    {
        private static void Postfix(Widget widget, ListControl<LobbyData> ____listControl)
        {
            var app = Translator.Instance;
            var namePane = widget.FindWidget("scroll-view").Parent.Rect;
            var descPane = widget.FindWidget("scroll-view-description").Parent.Rect;
            var topLeft = new Vector2(0,1);
            TranslationUI.Switch(widget, namePane, Area.Names, topLeft, new Vector2(103,-30));
            TranslationUI.Icon(namePane, topLeft, new Vector2(145,-30), 32, true, () => app.PickLanguage(widget));
            TranslationUI.Switch(widget, descPane, Area.Description, Vector2.one, new Vector2(-27,-30));
            TranslationUI.Notice(widget, widget.FindWidget("search-input").Rect, new Vector2(1,.5f), new Vector2(-168,0), 300);
            ____listControl.CreateListItem += (row, item) =>
            {
                var label = row.FindWidget<TextWidget>("item-name");
                TranslationLine.Bind(label, Area.Names, item.Item.Name, item.Name);
            };
            if (!app.Configured) app.PickLanguage(widget);
        }
    }

    [HarmonyPatch(typeof(ServerBrowserDialogScript), "UpdateSelectedStatus")]
    internal static class DescriptionSelected
    {
        private static void Postfix(ListItem<LobbyData> item, TextWidget ____descriptionText)
        {
            if (____descriptionText == null) return;
            string original = ____descriptionText.RichText ?? "";
            string description = item?.Item.Description;
            string prefix = !string.IsNullOrEmpty(description) && original.EndsWith(description, StringComparison.Ordinal)
                ? original.Substring(0,original.Length-description.Length) : original;
            TranslationLine.Bind(____descriptionText, Area.Description, description, original, text => prefix + text);
        }
    }

    [HarmonyPatch(typeof(MultiplayerChatScript), "OnWidgetInitialized")]
    internal static class ChatOpened
    {
        private static void Postfix(Widget widget, InputWidget ____chatInput)
        {
            if (____chatInput == null) return;
            var bar = ____chatInput.Parent.Rect;
            var right = new Vector2(1,.5f);
            var app = Translator.Instance;
            TranslationUI.Switch(widget, bar, Area.Chat, right, new Vector2(23,0));
            TranslationUI.Icon(bar, right, new Vector2(63,0), 32, true, () => app.PickLanguage(widget));
            TranslationUI.Notice(widget, bar, right, new Vector2(202,0), 235);
        }
    }

    [HarmonyPatch(typeof(MultiplayerChatScript), "SetOpen")]
    internal static class ChatExpanded
    {
        private static void Postfix(MultiplayerChatScript __instance, bool open)
        {
            if (open && !Translator.Instance.Configured) Translator.Instance.PickLanguage(__instance.Widget);
        }
    }

    internal static class ChatDisplay
    {
        internal static bool IsOtherPlayer(ChatMessages.ChatMessage message)
        {
            var local = SPGame.Instance.NetworkGameManager.LocalPlayer;
            return local != null && message?.PlayerName != null && message.OwnerId >= 0 && message.OwnerId != local.OwnerId
                && !SPGame.Instance.Settings.Gameplay.Multiplayer.DisableChat.Value;
        }

        internal static TranslationLine Bind(Widget owner, TextWidget label, ChatMessages.ChatMessage message, bool preview)
        {
            string template = owner.Stylesheet.GetConstant("ChatMessageFormat");
            return TranslationLine.Bind(label, Area.Chat, message.MessageText, label.RichText,
                text => template.Replace("{Name}", message.PlayerName)
                                .Replace("{Message}", preview ? StringUtility.ClampString(text, 200) : text),
                Translator.Instance.ForMessage(message));
        }
    }

    [HarmonyPatch(typeof(MultiplayerChatScript), "CreateMessageWidget")]
    internal static class MessageCreated
    {
        private static void Postfix(MultiplayerChatScript __instance, ChatMessages.ChatMessage message)
        {
            if (!ChatDisplay.IsOtherPlayer(message)) return;
            var owner = __instance.Widget;
            var list = owner.FindWidget("chat-messages");
            var label = list.Widgets[0].GetComponentInChildren<TextWidget>(true);
            ChatDisplay.Bind(owner, label, message, false).AddMessageIcon(owner);
        }
    }

    [HarmonyPatch(typeof(MultiplayerChatScript), "OnChatMessageReceived")]
    internal static class PreviewReceived
    {
        private static void Postfix(MultiplayerChatScript __instance, ChatMessages.ChatMessageEventArgs e, Widget ____chatPreview)
        {
            var label = ____chatPreview.FindWidget<TextWidget>("chat-preview-text");
            if (ChatDisplay.IsOtherPlayer(e.Message)) ChatDisplay.Bind(__instance.Widget, label, e.Message, true);
            else if (label.GetComponent<TranslationLine>() != null)
                TranslationLine.Bind(label, Area.Chat, null, label.RichText);
        }
    }
}
