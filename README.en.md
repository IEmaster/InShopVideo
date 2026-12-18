# In-Shop Video Lounge - Watch Douyin and Videos In-Game · Test build 0.2.2

**Updated for game version 1.0.1.5**

In Auto mode the window remembers the game's language and updates it when you switch languages. This avoids querying Unity every frame. Manual language choices work independently. Existing saves remain compatible.

Browse websites and watch video inside a draggable game window. Douyin is the default homepage. Any HTTP/HTTPS website is accepted, including custom ports and bare domain names. No additional browser installation is required.

## Controls

Launch through Steam, enable the mod and restart when prompted. In a shop save, click the draggable **Video** floating button. Its position is remembered. The title bar is removed. Only More and Hide remain visible. More reveals the address bar, Home, Back, Reload and Mute. Home opens Douyin. The webpage has equal left/right margins. Drag the empty toolbar area to move and the small cyan bottom-right corner to resize.

The floating button and Hide both hide the existing window and browser without loading the homepage again. The current page and in-page playback position remain in the same live browser session. Steam background mode pauses hidden media; the website may require a click to resume. Leaving the save, disabling the mod or exiting the game releases the browser. Exact playback position is not restored across game restarts.

**No mod hotkeys, including F6.** Website typing, IME, clipboard and website keyboard controls remain available while focused. Escape is passed to the website.

## Resolution

The webpage texture follows the viewport's actual screen pixels. Steam DPI scaling preserves CSS layout and font size. Resize, display-resolution changes and reopening trigger resolution checks. Pointer coordinates use physical surface pixels. Rendering is bounded to 3840×2160 and the hardware texture limit, preserving aspect ratio when reduced. Actual video quality still depends on Douyin, the source stream, account and network.

Settings include Simplified Chinese, Traditional Chinese and English, and a 10–60 FPS redraw cap. Default logical viewport: 800×450 at 30 FPS. Larger frames cost more CPU/GPU time.

## Installation

Extract into `Probably Stolen/Mods/InShopVideo/`, with manifest.xml and InShopVideo.dll directly inside. Restart to load a replaced DLL. Requires Steam and the **steam** capability. Uses the game's Steam HTML Surface; no extra CEF, WebView2 or companion mod. Website login, regional and format restrictions still apply. The mod does not inspect/export cookies or save login transit URLs. Local file upload is unsupported.

Window interaction blocks input from reaching shop actions. Video viewing does not pause the game or modify inventory, money, orders or saves.

## Validation

Tests cover window behavior, game APIs and language initialization. An earlier headless Steam test confirmed a 1600×900 frame with 800×450 CSS layout at DPR 2, accurate pointer mapping, and page-state retention after hide/show without navigation. No game windows or user input were controlled. Actual 4K game visuals, floating-button dragging and website-specific playback still need manual in-game acceptance; this is a test build.

API: https://partner.steamgames.com/doc/api/ISteamHTMLSurface

![Cover](https://raw.githubusercontent.com/IEmaster/InShopVideo/main/docs/cover-landscape.png)

## Project links

- [Subscribe on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3846742078)
- [GitHub source](https://github.com/IEmaster/InShopVideo)
- [Latest installable download](https://github.com/IEmaster/InShopVideo/releases/latest)
- [简体中文](README.md) · [繁體中文](README.zh-Hant.md)

## Build from source

Install the Visual Studio C# compiler, then run `./build.ps1 -GamePath "<Probably Stolen installation>" -Tests` in PowerShell. Game assemblies are referenced locally and never redistributed. ZIP output is in `dist/`. Follow [RELEASING.md](https://github.com/IEmaster/InShopVideo/blob/main/RELEASING.md) to keep GitHub and the existing Workshop item synchronized.

## Cover and gallery

The main cover is 16:9 landscape. The original square artwork remains in the Workshop gallery.

[Original square artwork](https://raw.githubusercontent.com/IEmaster/InShopVideo/main/docs/cover.png)
