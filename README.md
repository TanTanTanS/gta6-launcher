# Larp Launcher

A single-exe launcher for **larp** — the community-enhanced Xbox Series → Windows compatibility layer for *Grand Theft Auto VI* (title id `7952987A`).

It wraps `bin\larp.exe` in a GTA VI themed UI, remembers your folders, installs/updates Larp for you, opens the account screen for you, and can open the game-files share link — in six languages.

**English** · [简体中文](#中文简体) · [繁體中文](#中文繁體) · [Русский](#русский) · [Français](#français) · [日本語](#日本語)

[![Latest release](https://img.shields.io/github/v/release/TanTanTanS/larp-launcher?label=download&color=ff2d6f)](https://github.com/TanTanTanS/larp-launcher/releases/latest)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-blue)]()
[![License](https://img.shields.io/badge/license-MIT-green)]()

![Larp Launcher main window](docs/screenshots/main.jpg)

---

## English

### What it does

| | |
|---|---|
| **One file** | `Larp-Launcher.exe`, ~1.2 MB, no installer, uses the .NET Framework 4.x that ships with Windows |
| **Six languages** | 简体中文 · 繁體中文 · English · Русский · Français · 日本語 — switch live, remembered in `launcher.ini` |
| **First-run wizard** | No game folder → button becomes *Set up game*. Game set but no Larp → button becomes *Install Larp*, downloads the latest `FULL` package from GitHub and unpacks it into `<game>\Larp` |
| **One-click updates** | Checks `larpcity/larp` releases on startup. When a newer release exists the Play button turns into **Update to vX.Y.Z**; while downloading it becomes a grey, non-clickable **Updating…** button |
| **Offline updates** | *Settings → Offline update* applies a local `larp-*-windows-UPDATE.zip` |
| **Safe update** | `data/`, `cache/`, `logs/`, saves are never touched; `options.ini` / `controls.ini` / `game-dir.txt` are backed up as `.bak-<time>` |
| **Auto start flow** | Brings the game window to the foreground, detaches the IME (Chinese IME eats game keys), then presses **F** (select account) and **Shift** (PLAYER confirm) for you |
| **Game-files button** | *Settings → Get game files* opens the Quark Drive share page in your default browser and copies the extraction code to the clipboard |
| **Clean UI** | Fully custom-painted dark window, transparent window buttons, per-request version/update row, live FPS from Larp |

### Requirements

- Windows 10/11 x64
- NVIDIA RTX GPU (Larp's DLSS / frame generation are NVIDIA-only)
- Your **own** game files — this project contains no game files, no keys, no DLLs
- The [larp](https://github.com/larpcity/larp) package (the launcher can install it for you)

### Install & first run

1. Download `Larp-Launcher.exe` from [Releases](https://github.com/TanTanTanS/larp-launcher/releases/latest).
2. Put it anywhere — next to the game, in the Larp folder, on the desktop…
3. **Right click → Run as administrator once.** This lets it write the NVIDIA shader-heap profile (`larp.exe nv-profile --mb 2048`) that prevents the `0x887A0005` device-removed crash. You don't need admin afterwards.
4. Click the big button: it walks you through the states:

   | Button shows | Meaning | What happens |
   |---|---|---|
   | **Set up game** (blue) | no game folder | pick the folder containing `game_scarlett_master.exe` |
   | **Install Larp** (orange) | game set, Larp missing | downloads the latest GitHub `FULL` package, unpacks it to `<game>\Larp` |
   | **Update to vX.Y.Z** (orange) | update available | downloads and applies the `UPDATE` zip, then says it is done |
   | **Play** (pink) | everything ready | starts Larp and auto-passes the account screen |

5. In game: **F10** opens Larp's menu, **F9** the performance panel. Keyboard layout is the bundled `controls.ini` (see table below).

### Settings drawer

![Settings drawer](docs/screenshots/settings-drawer.jpg)

Click **Settings** in the top-right corner. From there you can:

- change the **LARP folder** and the **game folder**
- **Export config** — packs `settings.ini` (graphics) + `controls.ini` (keys/mouse) + `options.ini` into a zip
- **Import config** — restores that zip (old files are backed up automatically); useful when switching PCs
- **Help** — the in-app quick guide
- **Offline update** — apply a `larp-*-windows-UPDATE.zip` you downloaded elsewhere
- **Get game files** — open the Quark Drive game-files share and copy the code (see below)
- **Language** — switch the UI language live

### Language

![Language dropdown](docs/screenshots/language-dropdown.jpg)

Pick one of six languages from the dark dropdown — the whole window repaints immediately:

| Language | UI | Help |
|---|---|---|
| 简体中文 | default | ✔ |
| 繁體中文 | ✔ | ✔ |
| English | ✔ | ✔ |
| Русский | ✔ | ✔ |
| Français | ✔ | ✔ |
| 日本語 | ✔ | ✔ |

The choice is stored in `launcher.ini` next to the exe (`lang=zhCN`, `zhTW`, `en`, `ru`, `fr`, `ja`).

### Updates

The launcher checks the latest release of `github.com/larpcity/larp` when it starts (a small ↻ button below Play re-checks). When a newer release exists:

1. Play turns into **Update to vX.Y.Z** (orange).
2. Click it — it downloads the release's `UPDATE` zip (through `gh-proxy.com` / `ghproxy.net` / `ghfast.top` automatically if GitHub is slow/blocked).
3. The button becomes a grey **Updating…** and cannot be clicked again while the update runs.
4. After the files are replaced, `data/`, `cache/`, `logs/` stay untouched, configs are backed up, and the button turns back into **Play**.

If you are offline or GitHub is unreachable: download a `larp-*-windows-UPDATE.zip` yourself and use **Settings → Offline update**.

### Game files share link

![Game files button](docs/screenshots/game-files.jpg)

**Settings → Get game files** opens the Quark Drive share page in your default browser and copies the extraction code **37LA** to the clipboard. Paste it on the share page to access the game files.

- Share link: <https://pan.quark.cn/s/b7668b9db1ac>
- Extraction code: **37LA**

> The share link belongs to its uploader. Nothing is bundled with this launcher.

### Account screen / IME

On the title's account screen the game shows key caps **选择账户 [F]** and **PLAYER [Shift]**. The launcher, after starting Larp:

1. brings the game window to the foreground (the title can create its window without taking focus),
2. detaches the IME from that window — a Chinese IME would otherwise swallow **F** and **Shift**,
3. presses **F**, waits, then **Shift**, and keeps retrying until the game leaves the account screen.

Set the environment variable `GTA_AUTOPASS=0` if you want to do it manually.

### In-game keys (bundled `controls.ini`)

| Key | Action |
|---|---|
| F | enter / exit vehicle, select account |
| Shift | sprint, handbrake, PLAYER confirm |
| Enter | confirm |
| Esc | pause menu / back |
| WASD / Space / E / Q / Ctrl / Tab | standard GTA VI PC layout |
| M | map (mouse on the map is disabled) |
| Z / X / C / V / P | standard GTA VI PC layout |
| F9 / F10 | Larp performance panel / Larp settings |

### Configuration file

`launcher.ini` is created next to the exe:

```ini
game_dir=F:\Grand Theft Auto VI
larp_dir=F:\Grand Theft Auto VI\Larp
lang=en
```

Delete it to start over with the first-run wizard.

### Command line

```text
Larp-Launcher.exe --check-update            # print the update check result to %TEMP%\larp-updater-result.txt
Larp-Launcher.exe --apply-zip "larp-x.zip"  # apply an UPDATE zip without the GUI
Larp-Launcher.exe --play                    # start the game immediately
```

### Troubleshooting

| Symptom | Fix |
|---|---|
| Black screen after the account screen, GPU ~99 %, VRAM ~9 GB | normal — shaders/pipelines compile on the first start; wait 1–2 minutes |
| `0x887A0005` device removed | run the launcher once as administrator so it can set the NVIDIA shader-heap profile |
| Keyboard does nothing on the account screen, only F9/F10 work | another app has focus, or a Chinese IME is capturing the keys — the launcher detaches the IME automatically, but if you start Larp by hand press **Win+Space** to switch to English first |
| Play button grey and unclickable | the game/Larp is running or an update/install is in progress — wait or quit the game |
| "The game is running — quit it before updating" | close the game window first, updates cannot overwrite `bin\larp.exe` while it is mapped |
| Download fails | try **Settings → Offline update**, or use a proxy/VPN for GitHub |
| Antivirus complains | the exe is a self-built .NET Framework single file; add an exclusion or rebuild it yourself with `build.ps1` |

### Build from source

Needs Windows with .NET Framework 4.x (the compiler ships with the OS):

```powershell
git clone https://github.com/TanTanTanS/larp-launcher.git
cd larp-launcher
powershell -ExecutionPolicy Bypass -File build.ps1
# -> dist\Larp-Launcher.exe
```

`build.ps1` embeds `assets/` into `src/GtaLauncher.cs` as base64 and compiles with `csc.exe`. All UI text lives in `src/l10n.tsv` (6 columns, `{NL}` = newline); regenerate `src/l10n.cs` with `tools/gen-l10n.ps1`. GitHub Actions builds the exe for every push and attaches it to `v*` tags.

> `assets/bg.jpg` is GTA VI key art © Rockstar Games, included only as fan-art for a non-commercial launcher. Remove it if you redistribute; the launcher still builds with a dark background.

### Disclaimer

Unofficial fan project. Not affiliated with Rockstar Games or Take-Two Interactive. No game files, DLLs, assets or keys are included. You must own the game and get the Larp package from its own repository.

### License

MIT — see [LICENSE](LICENSE).

---

## 中文（简体）

### 这是什么

给 **larp**（GTA VI Xbox Series → Windows 兼容层）做的单文件启动器：暗色 GTA VI 风格界面、六语言、自动装/更新 Larp、自动过账号选择画面、内置游戏本体分享链接按钮。

### 功能一览

- **单文件**：`Larp-Launcher.exe` 约 1.2 MB，免安装，直接用系统自带的 .NET Framework 4.x
- **六语言实时切换**：简体中文 / 繁體中文 / English / Русский / Français / 日本語，选择记在 `launcher.ini`
- **首次使用引导**：没设游戏目录 → 按钮变「配置游戏」；设了游戏但没 Larp → 按钮变「安装 Larp」，自动从 GitHub 下载最新 FULL 包并解压到 `<游戏目录>\Larp`
- **一键更新**：启动时检查 `larpcity/larp` 最新 release；有新版本时开始按钮变「更新到 vX.Y.Z」，点击后按钮变灰色「正在更新…」且不可点击，更新完成才恢复「开始游戏」
- **离线更新**：设置里「离线更新包」可手动选本地 `larp-*-windows-UPDATE.zip`
- **安全覆盖**：`data/`、`cache/`、`logs/`、存档不动；`options.ini` / `controls.ini` / `game-dir.txt` 自动备份 `.bak-时间`
- **自动开局**：把游戏窗口切到前台、摘掉输入法（中文输入法会吃掉按键），自动按 **F**（选择账户）、**Shift**（PLAYER 确认）
- **获取游戏本体**：设置里一键打开夸克网盘分享页，并自动复制提取码 **37LA**
- **纯自绘界面**：透明窗口按钮、版本/更新状态行、Larp 帧率显示

### 环境要求

- Windows 10/11 x64
- NVIDIA RTX 显卡（Larp 的 DLSS / 帧生成仅支持 NVIDIA）
- **你自己的游戏文件**（本仓库不含任何游戏文件）
- [larp](https://github.com/larpcity/larp) 包（启动器可以帮你下载安装）

### 安装与首次使用

1. 到 [Releases](https://github.com/TanTanTanS/larp-launcher/releases/latest) 下载 `Larp-Launcher.exe`
2. 放到任意位置（游戏目录、Larp 目录、桌面都行）
3. **第一次右键「以管理员身份运行」一次**：设置 NVIDIA 着色器堆（`larp.exe nv-profile --mb 2048`），避免 `0x887A0005` 设备移除崩溃；之后正常双击即可
4. 点主按钮，按提示走：

   | 按钮显示 | 含义 | 点击后 |
   |---|---|---|
   | **配置游戏**（蓝） | 还没设游戏目录 | 选含 `game_scarlett_master.exe` 的目录 |
   | **安装 Larp**（橙） | 有游戏但没 Larp | 下载 GitHub 最新 FULL 包并解压到 `<游戏目录>\Larp` |
   | **更新到 vX.Y.Z**（橙） | 有新版本 | 下载并应用 UPDATE 包，完成提示后恢复 |
   | **开始游戏**（粉） | 准备就绪 | 启动 Larp 并自动过账号画面 |

5. 进游戏后：**F10** 打开 Larp 菜单，**F9** 帧率面板

### 设置抽屉

![设置抽屉](docs/screenshots/settings-drawer.jpg)

点右上角「设置」打开抽屉，可以：

- 修改 **LARP 目录** / **游戏目录**
- **导出配置**：把 `settings.ini`（画面）+ `controls.ini`（按键鼠标）+ `options.ini` 打包成 zip
- **导入配置**：读取 zip 覆盖（旧文件自动备份），换电脑时用
- **使用说明**：应用内快速帮助（暗色弹窗）
- **离线更新包**：选本地 UPDATE zip 覆盖
- **获取游戏本体**：打开夸克网盘分享页并复制提取码
- **语言**：下拉切换界面语言

### 语言切换

![语言下拉](docs/screenshots/language-dropdown.jpg)

下拉选择即整个界面实时重绘，六种语言：简体中文 / 繁體中文 / English / Русский / Français / 日本語；选择写入 exe 同目录的 `launcher.ini`（`lang=zhCN`、`zhTW`、`en`、`ru`、`fr`、`ja`）。

### 更新流程

启动时会检查 `github.com/larpcity/larp` 最新 release（开始按钮下面小 ↻ 可手动重查）。有新版本时：

1. 开始按钮变成橙色「更新到 vX.Y.Z」
2. 点击后自动下载 UPDATE 包（GitHub 慢/被墙时自动尝试 `gh-proxy.com` / `ghproxy.net` / `ghfast.top` 代理）
3. 下载覆盖期间按钮变灰显示「正在更新…」，不可点击
4. 完成后 `data/`、`cache/`、`logs/` 不动、配置备份，按钮恢复「开始游戏」

离线时：自己下载 `larp-*-windows-UPDATE.zip`，用「设置 → 离线更新包」覆盖。

### 获取游戏本体

![获取游戏本体](docs/screenshots/game-files.jpg)

「设置 → 获取游戏本体」会：

1. 用系统默认浏览器打开夸克网盘分享页
2. 自动把提取码 **37LA** 复制到剪贴板

- 分享链接：<https://pan.quark.cn/s/b7668b9db1ac>
- 提取码：**37LA**

到网页粘贴提取码即可。分享链接归上传者所有，启动器本身不附带任何游戏文件。

### 账号画面 / 输入法

标题画面的账号选择会显示按键提示 **选择账户 [F]**、**PLAYER [Shift]**。启动器在启动 Larp 后会：

1. 把游戏窗口切到前台（标题窗口可能不会自动抢焦点）
2. 摘掉该窗口的输入法（中文输入法会吞掉 F 和 Shift）
3. 自动按 **F** → 等一会 → **Shift**，并持续重试直到离开账号画面

想自己手动按：设置环境变量 `GTA_AUTOPASS=0` 后启动。

### 游戏内按键（controls.ini）

| 按键 | 作用 |
|---|---|
| F | 上下车、选择账户 |
| Shift | 冲刺、手刹、PLAYER 确认 |
| Enter | 确认 |
| Esc | 暂停菜单 / 返回 |
| WASD / Space / E / Q / Ctrl / Tab | 标准 GTA VI PC 布局 |
| M | 地图（地图鼠标已关） |
| Z / X / C / V / P | 标准 GTA VI PC 布局 |
| F9 / F10 | Larp 帧率面板 / Larp 设置 |

### 配置文件

exe 同目录会生成 `launcher.ini`：

```ini
game_dir=F:\Grand Theft Auto VI
larp_dir=F:\Grand Theft Auto VI\Larp
lang=zhCN
```

删掉它就会重新走首次配置流程。

### 命令行

```text
Larp-Launcher.exe --check-update            # 检查更新，结果写到 %TEMP%\larp-updater-result.txt
Larp-Launcher.exe --apply-zip "larp-x.zip"  # 不开界面直接应用 UPDATE 包
Larp-Launcher.exe --play                    # 直接启动游戏
```

### 常见问题

| 现象 | 处理 |
|---|---|
| 过了账号画面黑屏、GPU 99%、显存 ~9 GB | 正常，首次进游戏在编译着色器/管线，等 1–2 分钟 |
| `0x887A0005` 设备移除 | 用管理员身份运行一次启动器，让它设置 NVIDIA 着色器堆 |
| 账号画面键盘没反应，只有 F9/F10 有用 | 中文输入法抢了按键，启动器会自动摘输入法；手动启动 Larp 时先按 **Win+Space** 切英文 |
| 开始按钮变灰点不动 | 游戏/Larp 正在运行，或正在更新/安装，等它结束 |
| 提示「游戏正在运行，请先退出游戏再更新」 | 先关游戏窗口，`bin\larp.exe` 被占用时无法覆盖 |
| 下载失败 | 用「设置 → 离线更新包」，或者挂代理/VPN |
| 杀毒软件报毒 | 这是自己编译的 .NET 单文件，加白名单，或用 `build.ps1` 自己重新编译 |

### 从源码构建

需要 Windows + .NET Framework 4.x（系统自带编译器）：

```powershell
git clone https://github.com/TanTanTanS/larp-launcher.git
cd larp-launcher
powershell -ExecutionPolicy Bypass -File build.ps1
# 生成 dist\Larp-Launcher.exe
```

`build.ps1` 会把 `assets/` 里的素材以 base64 注入 `src/GtaLauncher.cs` 再调用 `csc.exe` 编译。所有界面文字在 `src/l10n.tsv`（6 列，`{NL}` 表示换行），改完用 `tools/gen-l10n.ps1` 重新生成 `src/l10n.cs`。GitHub Actions 会在每次 push 时构建，推 `v*` tag 自动发布到 Releases。

> `assets/bg.jpg` 是 GTA VI 主视觉图 © Rockstar Games，仅作为非商业粉丝启动器使用；重新分发前可自行删除，删掉后仍能编译（会使用深色背景）。

### 免责声明

非官方粉丝项目，与 Rockstar Games / Take-Two Interactive 无关。不含任何游戏文件、DLL、素材或密钥。你需要自己拥有游戏，并从 Larp 官方仓库获取 Larp 包。

### 许可

MIT，见 [LICENSE](LICENSE)。
---

## 繁體中文

**larp**（GTA VI Xbox Series → Windows 相容層）的單檔啟動器：暗色 GTA VI 風格介面、六語系、自動安裝／更新 Larp、自動通過帳號選擇畫面、內建遊戲本體分享連結按鈕。

### 使用方式

1. 到 [Releases](https://github.com/TanTanTanS/larp-launcher/releases/latest) 下載 `Larp-Launcher.exe`
2. 放到任意位置，第一次**以系統管理員身分執行一次**（設定 NVIDIA 著色器堆，避免 `0x887A0005` 崩潰）
3. 依按鈕提示操作：**設定遊戲** → **安裝 Larp** → **開始遊戲**
4. 遊戲內：F10 開啟 Larp 選單，F9 顯示幀率；帳號畫面按 F（選擇帳戶）、Shift（PLAYER 確認），啟動器會自動按
5. 設定抽屜可切換語言、匯出／匯入設定、離線更新、**取得遊戲本體**（夸克網盤，提取碼 37LA 自動複製）

---

## Русский

Одностраничный лаунчер для **larp** — слоя совместимости GTA VI (Xbox Series → Windows). Тёмный интерфейс в стиле GTA VI, 6 языков, автоматическая установка и обновление Larp, автоматическое прохождение экрана выбора аккаунта, кнопка ссылки на файлы игры.

### Как пользоваться

1. Скачайте `Larp-Launcher.exe` из [Releases](https://github.com/TanTanTanS/larp-launcher/releases/latest)
2. Положите в любое место и **один раз запустите от имени администратора** (настройка кучи шейдеров NVIDIA, чтобы не было `0x887A0005`)
3. Жмите кнопку по подсказкам: **Настроить игру** → **Установить Larp** → **Играть**
4. В игре: F10 — меню Larp, F9 — панель FPS; на экране аккаунта лаунчер сам нажмёт F (выбор аккаунта) и Shift (подтверждение PLAYER)
5. В настройках: смена языка, экспорт/импорт конфигурации, офлайн-обновление, **Получить файлы игры** (Quark Drive, код 37LA копируется автоматически)

---

## Français

Lanceur monofichier pour **larp** — la couche de compatibilité GTA VI (Xbox Series → Windows). Interface sombre façon GTA VI, 6 langues, installation/mise à jour automatique de Larp, passage automatique de l'écran de sélection de compte, bouton de lien vers les fichiers du jeu.

### Utilisation

1. Téléchargez `Larp-Launcher.exe` depuis [Releases](https://github.com/TanTanTanS/larp-launcher/releases/latest)
2. Placez-le où vous voulez et **lancez-le une fois en administrateur** (réglage du tas de shaders NVIDIA pour éviter `0x887A0005`)
3. Suivez le bouton : **Configurer le jeu** → **Installer Larp** → **Jouer**
4. En jeu : F10 ouvre le menu Larp, F9 le panneau FPS ; sur l'écran de compte, le lanceur appuie sur F (choix du compte) puis Shift (confirmation PLAYER)
5. Dans les réglages : langue, export/import de config, mise à jour hors ligne, **Obtenir les fichiers du jeu** (Quark Drive, code 37LA copié automatiquement)

---

## 日本語

**larp**（GTA VI Xbox Series → Windows 互換レイヤー）用の単体 exe ランチャーです。GTA VI 風のダーク UI、6 言語対応、Larp の自動インストール／更新、アカウント選択画面の自動突破、ゲーム本体の共有リンクボタンを備えています。

### 使い方

1. [Releases](https://github.com/TanTanTanS/larp-launcher/releases/latest) から `Larp-Launcher.exe` をダウンロード
2. 任意の場所に置き、初回のみ**管理者として実行**（NVIDIA シェーダーヒープ設定、`0x887A0005` 対策）
3. ボタンの案内どおりに：**ゲームを設定** → **Larp をインストール** → **ゲーム開始**
4. ゲーム内：F10 で Larp メニュー、F9 でフレームレート表示。アカウント画面では F（アカウント選択）→ Shift（PLAYER 確認）を自動入力
5. 設定パネル：言語切替、設定のエクスポート／インポート、オフライン更新、**ゲーム本体を取得**（Quark ドライブ、コード 37LA を自動コピー）
## Releases / 发行版

Each release has a bilingual description (English + 中文) and the same free/open-source anti-scam notice. 每个发行版都带中英双语说明和免费开源/防诈骗声明。

| Version | Highlights / 内容 |
|---|---|
| [v1.3.0](https://github.com/TanTanTanS/larp-launcher/releases/tag/v1.3.0) | Background viewer (large preview, transparent arrows, no flicker) · 背景查看器（大图预览、透明箭头、无闪烁） |
| [v1.4.1](https://github.com/TanTanTanS/larp-launcher/releases/tag/v1.4.1) | Self-update verified build · 自更新实测通过版本 |
| [v1.4.0](https://github.com/TanTanTanS/larp-launcher/releases/tag/v1.4.0) | Launcher self-update button · 启动器「更新启动器」一键自更新 |
| [v1.2.0](https://github.com/TanTanTanS/larp-launcher/releases/tag/v1.2.0) | 11-wallpaper slideshow · 11 张壁纸轮播 |

All releases: <https://github.com/TanTanTanS/larp-launcher/releases>
