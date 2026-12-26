# SP2 多人房间自动翻译

[English](../README.md) · [下载 Windows x64 版](https://github.com/EEEureka/SP2-Auto-Translation/releases/latest)

用自己熟悉的语言浏览 SimplePlanes 2 多人房间、阅读房主的说明和其他玩家的聊天。只需要在自己的电脑上安装，房主和其他玩家可以照常使用原版游戏。

![房间列表里，测试房名显示为“一起飞翔”，右侧描述显示为“请在机场等候。”](https://cdn.jsdelivr.net/gh/EEEureka/SP2-Auto-Translation@8a4c59e9ed4b6e1d3627cd2f983d43cdbb076c8c/doc/media/room-preview.png)

## 安装

先关闭游戏。在 Steam 库中右键点击 **SimplePlanes 2 → 管理 → 浏览本地文件**，打开能看到 `SimplePlanes 2.exe` 的目录。

| 你的情况 | 下载与安装 |
| --- | --- |
| 第一次装 BepInEx 插件 | 下载文件名以 `win-x64.zip` 结尾的安装包，把压缩包**里面的内容**直接解压到游戏目录。完整包已包含 BepInEx 5.4.23.5 Mono x64。 |
| 已装 BepInEx 5 Mono x64 | 只下载 `SP2MultiplayerTranslator.dll`，放入游戏的 `BepInEx/plugins/`。更新时替换同名文件。 |

启动游戏，打开多人房间列表。首次使用会弹出语言选择页，之后可点房间名称表头旁的**地球图标**重新打开。[下载安装包、独立 DLL 和 SHA-256 校验文件](https://github.com/EEEureka/SP2-Auto-Translation/releases/latest)

## 在游戏中使用

在 **Select Your Local Language** 页面选择自己的语言。面板提供 24 种常用语言，也可以在底部填写 Google 翻译支持的语言代码，例如匈牙利语 `hu`，然后点 **OK**。目标语言和三个区域的开关都会保存。

| 位置 | 文/A 图标的作用 |
| --- | --- |
| 房间列表的名称表头 | 切换所有房间名称的原文和自动翻译。 |
| 房间描述标题旁 | 切换房主填写的描述。游戏版本和房间设置按游戏原样显示。 |
| 飞行中 → 侧边菜单 → 多人设置（v0.1.2 起） | 名称和介绍右侧各有一个图标，可以分别切换原文和译文。两项设置与房间列表同步。房主切回原文后可以编辑介绍。 |
| 展开的聊天框 | 输入框旁的图标控制收到的玩家消息。每条消息旁还有独立图标，可以单独查看原文或请求翻译。自己发送的消息按输入的内容发出。 |

区域图标填充时，该区域已开启自动翻译。单条消息的图标填充时，当前显示译文，空心时显示原文。译文返回前可以直接阅读原文。

[多人设置中的原文](https://cdn.jsdelivr.net/gh/EEEureka/SP2-Auto-Translation@8a4c59e9ed4b6e1d3627cd2f983d43cdbb076c8c/doc/forum/media/settings-original.png) · [开启翻译后的效果](https://cdn.jsdelivr.net/gh/EEEureka/SP2-Auto-Translation@8a4c59e9ed4b6e1d3627cd2f983d43cdbb076c8c/doc/forum/media/settings-translated.png)

![语言面板显示简体中文、繁體中文、한국어、ไทย等语言按钮](https://cdn.jsdelivr.net/gh/EEEureka/SP2-Auto-Translation@8a4c59e9ed4b6e1d3627cd2f983d43cdbb076c8c/doc/media/language-picker-preview.png)

## 字体与缺字

从 v0.1.3 起，游戏的中文字体缓存用满后会按需增加新页，无需另装 SP2 Chat Font Fix。已安装并加载 SP2 Chat Font Fix 0.2.0 或更高版本时，中文字体仍由它管理，沿用它的设置。

遇到游戏字体缺少的字符时，插件会尝试用已安装的系统字体补齐。如果某种文字仍显示为方框，请安装对应的 Windows 补充字体并重启游戏。语言选择页中无法显示的语言名称会改用英文。

## 翻译服务与断线

启用后，插件通过 HTTPS 把待翻译的正文发给 Google 翻译，由它自动识别原文语言。玩家无需登录或填写 API 密钥，电脑需要能连接 Google 翻译。插件使用的是网页端接口，服务可能限流或调整。

服务不可用时，游戏继续显示原文。本次游戏中已经翻译过的文字可以复用内存中的译文。服务恢复后，点击某条聊天消息旁的图标即可补译。

## 配置与卸载

设置保存在 `BepInEx/config/sp2.multiplayer.translator.cfg`。卸载时关闭游戏，移除 `BepInEx/plugins/SP2MultiplayerTranslator.dll` 即可。下次想沿用原来的设置，可以保留配置文件。[源码构建说明](../README.md#build-from-source) · [随包组件及许可证](../THIRD_PARTY_NOTICES.md)
