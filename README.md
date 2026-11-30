# Minions Paradise — Open Paradise (REVAMP)

A preservation and modernization project for EA's *Minions Paradise*, rebuilt without DLC/AssetBundle dependencies and structured for dual compatibility with **Unity 5.3.5p4** and **Unity 6000.3.x**.

---

## Key Features

### Core Architecture
- **DLC-Free Local Assets:** All game content is consolidated under `Assets/_Game/Content/Resources/` and indexed via `KampaiAssetManifest.json` / `.bytes` (`KampaiResources`), eliminating remote `.unity3d` AssetBundle downloads.
- **Clean `_Game/` & `ThirdParty/` Layout:** Game scripts (`_Game/Scripts/{Audio,Core,Editor,Gameplay,Services,UI,Utilities}`), scenes (`_Game/Scenes/`), art, animations, and shaders are cleanly separated from third-party SDKs (`ThirdParty/`) and native plugins (`Plugins/`). No `.asmdef` files are used so Unity 5.3.5p4 remains supported.
- **Dual Unity 5 & Unity 6 Workspace:**
  - `REVAMP/Minionsparadise` opens in **Unity 5.3.5p4**.
  - `REVAMP_U6/Minionsparadise` opens in **Unity 6000.3.x** with its own isolated `ProjectSettings/`, `Packages/`, `Library/`, `_Game/Scenes/`, and `_Game/Shaders/`, while sharing all other folders via NTFS junctions.
- **Unified Save Directory:** Both versions use `ElectronicArts` / `Minions Paradise` under `Application.persistentDataPath` (e.g. `%USERPROFILE%\AppData\LocalLow\ElectronicArts\Minions Paradise` on Windows).

### Gameplay, Mods & Custom Features
- **Online & Offline Modes:**
  - **Default Mode Toggle (`DEFAULT: ONLINE / OFFLINE`):** Choose whether the game attempts server connection at startup or boots directly into offline mode. When `DEFAULT: ONLINE` is set and the server is unreachable, you can temporarily play offline without overwriting your default preference.
  - **Status Indicator:** Displays `ONLINE` (green) or `OFFLINE` (red) in the Mods menu.
- **Mods Menu (`ModsPanelMediator`):**
  - Language switcher (including `lolcat` and `minion` when enabled).
  - Day / Night / Auto cycle (`DayNightCycleManager`) with persistent `NightMode_Pref`.
  - **Custom Night Soundtrack (`NIGHT MUSIC: CUSTOM / DEFAULT`):** Plays `Assets/_Game/Audio/Resources/NightTheme.mp3` during night mode while muting FMOD's music bus and respecting the in-game music volume slider.
  - **Shop Popups Toggle (`SHOP POPUPS: OFF / ON`):** Suppresses automatic/unsolicited upsell and sale popups while keeping manual store access and pending redemption popups.
  - **FPS Cap Toggle:** Cycles target frame rate (`60`, `120`, `UNCAPPED`).
  - **Christmas Event & Limited Buildings Toggles**, **Global Chat**, and **Debug Notification / Reload** actions.
- **Video Playback (`InGameVideoPlayer`):**
  - Supports local `.mp4` (`StreamingAssets/intro.mp4`) and HTTP/HTTPS streams (e.g. debug `stream` command) in Unity 6 via `VideoPlayer` + `UnityWebRequest`, and mobile `Handheld.PlayFullScreenMovie` in Unity 5.
- **Mock Store & Upsell Purchases:**
  - `StarterPack` and `Redeemable` offers are limited to 1 purchase/redemption (`PackUtil.HasPurchasedEnough`).
  - `Redeemable` offers are hidden from the shop list (`CurrencyStoreService`) and delivered via startup redemption popups.
  - Mock Store currency top-ups automatically complete the pending upsell transaction (`PurchaseSalePackCommand.InsufficientInputsCallback`).

---

## Getting Started

1. **Server:** Run `python kampai_server.py` inside `SERVER/` (or use `config-switcher.py` to switch between local and public server configs).
2. **Unity 5.3.5p4:** Open `REVAMP/Minionsparadise`.
3. **Unity 6000.3.x:** Open `REVAMP_U6/Minionsparadise`.

---

## How to Change the Project Version

When bumping the game version (for example, from `0.0.6` to `0.0.7`), update all three layers:

### 1. Client Version (Unity 5 & Unity 6)
1. **Unity Player Settings** (update in **both** `REVAMP` and `REVAMP_U6`):
   - Open `Edit -> Project Settings -> Player`
   - Set **Version** (`bundleVersion` in `ProjectSettings/ProjectSettings.asset`, e.g. `0.0.7`)
   - Under **Android -> Other Settings**, increment **Bundle Version Code** (`AndroidBundleVersionCode` in `ProjectSettings/ProjectSettings.asset`, e.g. `7`)
2. **Desktop / Editor Version String:**
   - Open `Assets/_Game/Scripts/Services/NativeDefault/NativeDefault.cs`
   - Update `BundleVersion` (line 23):
     ```csharp
     public string BundleVersion { get { return "0.0.7"; } }
     ```
   *(Android reads the APK's `versionName` via `NativeAndroid.cs`, while Windows/macOS/Editor use `NativeDefault.cs`.)*

### 2. Server Version & Definitions
1. **Server Config:**
   - Update `"latestVersion"` (and `"minimumVersion"` if applicable) in `SERVER/data/server_config_template.json` and the active config in `SERVER/data/configs/<id>.json` (note `SERVER/config.py` maps semver `0.0.7` -> version code `7`).
2. **Link Definitions to Client Version:**
   - Run `python SERVER/tools/manage_definitions.py` (or `link <app_version>`) to link the new client version (e.g. `0.0.7`) to its game definitions.

### 3. Packaging Release Builds (`package_builds.py`)
1. Place compiled builds in `BUILDS/`:
   - Windows client in `BUILDS/WIN/`
   - Unity 5 APK in `BUILDS/Android-U5/`
   - Unity 6 APK in `BUILDS/Android-U6/`
2. From the workspace root, run:
   ```bash
   python package_builds.py
   ```
   Enter the version (e.g. `0.0.7`) when prompted (or pass `--version 0.0.7`). The script will:
   - Package a clean `SERVER_{version}_{timestamp}.zip` (excluding `.env`, `players.db`, `__pycache__`, `tests/`, and `.git`).
   - Zip the Windows client build.
   - Rename the APKs to `OpenMP_Android_U5_{version}.apk` and `OpenMP_Android_U6_{version}.apk`.

---

*For educational and preservation purposes only.*
