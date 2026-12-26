# SP2 Auto Translation

[简体中文](doc/README.zh-CN.md) · [Download for Windows x64](https://github.com/EEEureka/SP2-Auto-Translation/releases/latest)

Read SimplePlanes 2 multiplayer room names, room descriptions, and other players’ chat in your own language. Install the plugin on your Windows PC and choose a target language once. You can join rooms hosted by players who do not have the plugin.

![The server browser displaying a translated room name and description](https://cdn.jsdelivr.net/gh/EEEureka/SP2-Auto-Translation@8a4c59e9ed4b6e1d3627cd2f983d43cdbb076c8c/doc/media/room-preview.png)

## Install

Close SimplePlanes 2. In Steam, right-click the game and choose **Manage → Browse local files** to open the folder containing `SimplePlanes 2.exe`.

| Your setup | What to download and where to put it |
| --- | --- |
| First BepInEx mod | Download the `win-x64.zip` package from the release and extract its **contents** next to `SimplePlanes 2.exe`. The ZIP includes BepInEx 5.4.23.5 Mono x64. |
| BepInEx 5 Mono x64 already installed | Download `SP2MultiplayerTranslator.dll` and put it in `BepInEx/plugins/`. To update, replace the existing copy. |

Start the game and open the multiplayer server browser. The language picker will appear on first use. If it doesn’t appear, look for the **globe** next to the room-name heading. [Release downloads and SHA-256 checksums](https://github.com/EEEureka/SP2-Auto-Translation/releases/latest)

## Choose what gets translated

Pick one of the 24 listed languages or enter a Google Translate language code, such as `hu` for Hungarian, and select **OK**. The globe reopens the picker. The plugin remembers your target language and the three display switches.

| Where | What the 文/A icon controls |
| --- | --- |
| Room list | Switch all room names between the original and your selected language. |
| Room description | Translate the host’s description. The game version and room settings stay readable as shown by the game. |
| In flight → Side menu → Multiplayer Settings (v0.1.2+) | Use the icons beside the server name and description to switch each one separately. These switches share their settings with the server browser. Hosts can switch back to the original description to edit it. |
| Open chat | Use the icon beside the chat input to set the default for incoming player messages. Use the icon on an individual message to check the original or translate just that message. Your own messages are sent as typed. |

A filled icon marks automatic translation for that area, or a translated message. An outlined message icon means the original is showing. Text appears immediately, so you can keep browsing or chatting while a translation is in progress.

[Multiplayer Settings with the original text](https://cdn.jsdelivr.net/gh/EEEureka/SP2-Auto-Translation@8a4c59e9ed4b6e1d3627cd2f983d43cdbb076c8c/doc/forum/media/settings-original.png) · [With translation enabled](https://cdn.jsdelivr.net/gh/EEEureka/SP2-Auto-Translation@8a4c59e9ed4b6e1d3627cd2f983d43cdbb076c8c/doc/forum/media/settings-translated.png)

![The language picker with 24 language options, a custom code field, and the English title Select Your Local Language](https://cdn.jsdelivr.net/gh/EEEureka/SP2-Auto-Translation@8a4c59e9ed4b6e1d3627cd2f983d43cdbb076c8c/doc/media/language-picker-preview.png)

## Font support

Starting with v0.1.3, the game's Chinese font can add more pages as new characters appear. SP2 Chat Font Fix is optional. If version 0.2.0 or newer is loaded, it continues to manage Chinese font pages using its own settings.

When the game lacks a glyph, the plugin checks installed system fonts. If a language still shows squares, install the matching Windows supplemental fonts and restart the game. If a language name cannot be rendered in the picker, it appears in English.

## Translation service and connection issues

When enabled, the plugin sends the text being translated to Google Translate over HTTPS. Google detects its source language. Players need internet access to Google Translate and can use it without an account or API key. This plugin uses Google Translate’s web endpoint, which can change or rate-limit requests.

If the service is unavailable, the original text stays visible. Previously translated text can be reused from memory during the same game session. After service recovers, click the icon on a missed chat message to retry.

## Settings and removal

BepInEx saves preferences in `BepInEx/config/sp2.multiplayer.translator.cfg`. To uninstall, close the game and remove `BepInEx/plugins/SP2MultiplayerTranslator.dll`. You can keep the configuration for a future install.

## Build from source

Run this from a Visual Studio Developer PowerShell with Roslyn `csc.exe` on PATH. Supply the path to your own Windows x64 game installation with BepInEx 5 Mono installed.

```powershell
.\build.ps1 -GameDir 'C:\path\to\SimplePlanes 2'
.\package.ps1 -GameDir 'C:\path\to\SimplePlanes 2'
```

You can also pass `-Compiler` with the full path to Roslyn. The build writes the DLL to `bin/`. Packaging writes the Windows ZIP, standalone DLL, and checksums to `release/`. [Bundled runtime and licenses](THIRD_PARTY_NOTICES.md)
