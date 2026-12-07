# GTA6 Launcher

A standalone single-file launcher for **larp** — the community-enhanced Xbox Series → Windows compatibility layer for *Grand Theft Auto VI* (Xbox build `7952987A`).

It wraps `bin\larp.exe` with a GTA VI themed UI, remembers your folders, auto-passes the account screen, tunes nothing behind your back, and can install / update Larp by itself.

[Русский](#русский) · [Français](#français) · [日本語](#日本語) · [繁體中文](#繁體中文)

---

## Features

- **Single exe** (~1.2 MB, no installer, no .NET download — uses the built-in .NET Framework 4.x)
- **6 languages**, switchable live: 简体中文 · 繁體中文 · English · Русский · Français · 日本語
- **First-run setup**
  - no game folder → button becomes **Set up game** and asks for the folder with `game_scarlett_master.exe`
  - game folder set but no Larp → button becomes **Install Larp**: downloads the `FULL` zip of the latest release from GitHub (direct, with automatic mirrors `gh-proxy.com` / `ghproxy.net` / `ghfast.top` for mainland China), extracts it to `<game>\Larp`, remembers the path
  - or point it at an existing Larp folder
- **Updates**
  - checks `github.com/larpcity/larp` releases on startup (small ↻ button to re-check)
  - when a newer release exists the Play button turns into **Update to vX.Y.Z** and applies the `UPDATE` zip in one click
  - *Settings → Offline update* lets you pick a local `larp-*-windows-UPDATE.zip`
  - `data/`, `cache/`, `logs/` are never touched; `options.ini` / `controls.ini` / `game-dir.txt` are backed up as `.bak-<time>`
- **Auto start flow**: launches the game, brings its window to the foreground, detaches the IME (Chinese IMEs swallow game keys), then presses **F** (select account) and **Shift** (confirm) — set `GTA_AUTOPASS=0` to disable
- Clean dark UI with the GTA VI key art, transparent window controls, live FPS from Larp (`F9`)

## Requirements

- Windows 10/11 x64
- NVIDIA RTX GPU (Larp's DLSS / frame generation are NVIDIA-only)
- Your own copy of the game files (this repo contains **no game files**)
- The [larp](https://github.com/larpcity/larp) package (the launcher can install it for you)

## Usage

1. Download `GTA6-Launcher.exe` from Releases.
2. Put it anywhere (next to the game, in the Larp folder, on the desktop…).
3. Run it. First time: right click → **Run as administrator** once, so it can set the NVIDIA shader-heap profile (`nv-profile --mb 2048`) that prevents `0x887A0005` device-removed crashes.
4. Follow the button: **Set up game** → **Install Larp** (or pick an existing Larp folder) → **Play**.

`launcher.ini` next to the exe stores the paths and the selected language:
```
game_dir=F:\Grand Theft Auto VI
larp_dir=F:\Grand Theft Auto VI\Larp
lang=en
```

### Command line

```
GTA6-Launcher.exe --check-update           # result in %TEMP%\larp-updater-result.txt
GTA6-Launcher.exe --apply-zip "larp-x.zip" # apply an UPDATE zip
GTA6-Launcher.exe --play                   # start the game immediately
```

### In-game keys (keyboard, from the bundled controls.ini)

| Key | Action |
|---|---|
| F | select account / enter vehicle |
| Shift | PLAYER confirm / sprint |
| Enter | confirm |
| Esc | menu / back |
| WASD, Space, E, Q, Ctrl, Tab, M, Z, X, C, V, P | standard GTA VI PC layout |
| F9 / F10 | Larp performance panel / settings menu |

## Build

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
# -> dist\GTA6-Launcher.exe
```

`build.ps1` embeds the files in `assets/` into `src/GtaLauncher.cs` and compiles with the .NET Framework `csc.exe` that ships with Windows. `assets/bg.jpg`, `assets/logo.png`, `assets/settings.ini`, `assets/controls.ini` are optional: without them the launcher still builds (dark background / default settings are applied on first run).

`src/l10n.tsv` holds all UI translations — columns: `zh-CN, zh-TW, English, Русский, Français, 日本語` (tab separated, `{NL}` = newline). Add a language or fix a translation there and run `tools/gen-l10n.ps1` if you changed the table.

> Background art in `assets/bg.jpg` is © Rockstar Games, used here for a fan-made launcher. Remove it if you redistribute.

## Disclaimer

Unofficial fan project. Not affiliated with Rockstar Games or Take-Two Interactive. No game files, DLLs, assets or keys are included. You must own the game and obtain the Larp package from its own repository.

## License

MIT — see [LICENSE](LICENSE).

---

## Русский

Официальный неофициальный лаунчер 😄 для **larp** (Xbox Series → Windows слой совместимости для GTA VI). Один exe, шесть языков, автопроверка обновлений, автоустановка Larp из GitHub (с прокси для Китая), авто-подтверждение экрана выбора аккаунта.

## Français

Lanceur autonome (un seul exe) pour **larp**. Six langues, mise a jour automatique de Larp (avec proxys GitHub), installation automatique du paquet FULL, passage automatique de l ecran de selection du compte.

## 日本語

**larp** 用の単体 exe ランチャーです。6 言語対応、Larp の自動インストール / アップデート（中国向けプロキシ対応）、アカウント選択画面の自動突破、一時停止なし。

## 繁體中文

**larp** 的單檔啟動器：六語系、自動安裝／更新 Larp（中國大陸自動走代理）、自動通過帳號選擇畫面、單一 exe 可直接帶走。