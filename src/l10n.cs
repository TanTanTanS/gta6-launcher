using System.Collections.Generic;

static class L
{
    public enum Lang { ZhCN, ZhTW, En, Ru, Fr, Ja }
    public static Lang Current = Lang.ZhCN;
    static readonly string[] Names = new string[] { "简体中文", "繁體中文", "English", "Русский", "Français", "日本語" };
    public static string LangName { get { return Names[(int)Current]; } }
    public static string Tag { get { return new string[] { "zhCN", "zhTW", "en", "ru", "fr", "ja" }[(int)Current]; } }
    public static void FromTag(string tag)
    {
        string[] tags = new string[] { "zhCN", "zhTW", "en", "ru", "fr", "ja" };
        for (int i = 0; i < tags.Length; i++) if (tags[i] == tag) { Current = (Lang)i; return; }
    }
    public static string Next() { Current = (Lang)(((int)Current + 1) % 6); return LangName; }
    static readonly Dictionary<string, string[]> Table = Build();
    public static string T(string zh)
    {
        if (Current == Lang.ZhCN || zh == null) return zh;
        string[] v;
        if (Table.TryGetValue(zh, out v))
        {
            string s = v[(int)Current - 1];
            if (!string.IsNullOrEmpty(s)) return s;
        }
        return zh;
    }
    static Dictionary<string, string[]> Build()
    {
        Dictionary<string, string[]> d = new Dictionary<string, string[]>();
        d["开始游戏"] = new string[] { "開始遊戲", "Play", "Играть", "Jouer", "ゲーム開始" };
        d["配置游戏"] = new string[] { "設定遊戲", "Set up game", "Настроить игру", "Configurer le jeu", "ゲームを設定" };
        d["安装 Larp"] = new string[] { "安裝 Larp", "Install Larp", "Установить Larp", "Installer Larp", "Larp をインストール" };
        d["更新到 "] = new string[] { "更新至 ", "Update to ", "Обновить до ", "Mettre à jour vers ", "更新先 " };
        d["设置"] = new string[] { "設定", "Settings", "Настройки", "Paramètres", "設定" };
        d["收起"] = new string[] { "收起", "Close", "Свернуть", "Fermer", "閉じる" };
        d["选择"] = new string[] { "選擇", "Browse…", "Выбрать", "Parcourir…", "選択" };
        d["导出配置"] = new string[] { "匯出設定", "Export config", "Экспорт настроек", "Exporter la config", "設定をエクスポート" };
        d["导入配置"] = new string[] { "匯入設定", "Import config", "Импорт настроек", "Importer la config", "設定をインポート" };
        d["使用说明"] = new string[] { "使用說明", "Help", "Справка", "Aide", "使い方" };
        d["日志"] = new string[] { "日誌", "Log", "Журнал", "Journal", "ログ" };
        d["离线更新包"] = new string[] { "離線更新包", "Offline update", "Офлайн-обновление", "Mise à jour hors ligne", "オフライン更新" };
        d["语言"] = new string[] { "語言", "Language", "Язык", "Langue", "言語" };
        d["就绪 · 配置自动写入 Larp 目录"] = new string[] { "就緒 · 設定自動寫入 Larp 目錄", "Ready · settings are written to the Larp folder", "Готово · настройки пишутся в папку Larp", "Prêt · les réglages sont écrits dans le dossier Larp", "準備完了 · 設定は Larp フォルダに自動保存" };
        d["本地版本 "] = new string[] { "本機版本 ", "Local version ", "Локальная версия ", "Version locale ", "ローカル版 " };
        d[" · 检查更新中…"] = new string[] { " · 檢查更新中…", " · checking for updates…", " · проверка обновлений…", " · recherche de mises à jour…", " · 更新を確認中…" };
        d[" · 已是最新"] = new string[] { " · 已是最新", " · up to date", " · обновлений нет", " · à jour", " · 最新です" };
        d[" · 发现新版本 "] = new string[] { " · 發現新版本 ", " · new version found ", " · найдена новая версия ", " · nouvelle version ", " · 新しいバージョン " };
        d["，可一键更新"] = new string[] { "，可一鍵更新", ", one-click update", ", обновление в один клик", ", mise à jour en un clic", "、ワンクリックで更新" };
        d[" · 发现 "] = new string[] { " · 發現 ", " · found ", " · найдено ", " · trouvé ", " · 見つかりました " };
        d["（无 UPDATE 包）"] = new string[] { "（無 UPDATE 包）", "(no UPDATE asset)", "(нет пакета UPDATE)", "(pas de paquet UPDATE)", "（UPDATE パッケージなし）" };
        d[" · 离线（检查更新失败）"] = new string[] { " · 離線（檢查更新失敗）", " · offline (update check failed)", " · офлайн (проверка не удалась)", " · hors ligne (échec de la vérification)", " · オフライン（更新確認に失敗）" };
        d["未设置游戏路径 —— 点左下角「配置游戏」选择游戏根目录"] = new string[] { "未設定遊戲路徑 —— 點左下角「設定遊戲」選擇遊戲根目錄", "No game path — click \"Set up game\" (bottom left) to choose the game root folder", "Путь к игре не задан — нажмите «Настроить игру» слева внизу", "Chemin du jeu non défini — cliquez sur « Configurer le jeu » en bas à gauche", "ゲームパスが未設定 — 左下の「ゲームを設定」でルートフォルダを選択" };
        d["已设置游戏，但没有 Larp —— 点左下角「安装 Larp」联网安装，或在设置里选择已有目录"] = new string[] { "已設定遊戲，但沒有 Larp —— 點左下角「安裝 Larp」連線安裝，或在設定裡選擇現有目錄", "Game set, but Larp not found — click \"Install Larp\" or pick an existing folder in Settings", "Игра задана, но Larp не найден — нажмите «Установить Larp» или укажите папку в настройках", "Jeu défini, mais Larp absent — cliquez sur « Installer Larp » ou choisissez un dossier dans Réglages", "ゲームは設定済みですが Larp がありません — 「Larp をインストール」を押すか設定でフォルダを選択" };
        d["尚未安装 Larp —— 点「安装 Larp」联网安装"] = new string[] { "尚未安裝 Larp —— 點「安裝 Larp」連線安裝", "Larp is not installed — click \"Install Larp\"", "Larp не установлен — нажмите «Установить Larp»", "Larp n est pas installé — cliquez sur « Installer Larp »", "Larp が未インストール — 「Larp をインストール」を押してください" };
        d["尚未设置游戏路径 —— 点「配置游戏」"] = new string[] { "尚未設定遊戲路徑 —— 點「設定遊戲」", "No game path — click \"Set up game\"", "Путь к игре не задан — нажмите «Настроить игру»", "Chemin du jeu non défini — cliquez sur « Configurer le jeu »", "ゲームパスが未設定 — 「ゲームを設定」を押してください" };
        d["F10 游戏内菜单 · F9 帧率面板 · 地图鼠标已关"] = new string[] { "F10 遊戲內選單 · F9 幀率面板 · 地圖滑鼠已關", "F10 in-game menu · F9 FPS panel · map mouse off", "F10 — меню в игре · F9 — панель FPS · мышь на карте отключена", "F10 menu en jeu · F9 panneau FPS · souris carte désactivée", "F10 ゲーム内メニュー · F9 フレームレート · マップのマウス無効" };
        d["Larp 社区增强版"] = new string[] { "Larp 社群增強版", "Larp Community Enhanced", "Larp Community Enhanced", "Larp Community Enhanced", "Larp Community Enhanced" };
        d[" · 画面已调优 · 手柄优先"] = new string[] { " · 畫面已調校 · 手把優先", " · graphics tuned · gamepad-first", " · графика настроена · приоритет геймпада", " · graphismes optimisés · manette prioritaire", " · 画質調整済み · ゲームパッド優先" };
        d["LARP 目录"] = new string[] { "LARP 目錄", "LARP folder", "Папка LARP", "Dossier LARP", "LARP フォルダ" };
        d["游戏目录"] = new string[] { "遊戲目錄", "Game folder", "Папка игры", "Dossier du jeu", "ゲームフォルダ" };
        d["（未指定，点右侧选择）"] = new string[] { "（未指定，點右側選擇）", "(not set — click Browse)", "(не задано — нажмите «Выбрать»)", "(non défini — cliquez sur Parcourir)", "（未設定 — 「選択」を押してください）" };
        d["Grand Theft Auto VI · Larp 启动器"] = new string[] { "Grand Theft Auto VI · Larp 啟動器", "Grand Theft Auto VI · Larp Launcher", "Grand Theft Auto VI · Запуск Larp", "Grand Theft Auto VI · Lanceur Larp", "Grand Theft Auto VI · Larp ランチャー" };
        d["开始游戏：按当前配置启动（首次会补齐画面配置、修 NVIDIA 着色器堆）。\n\n"] = new string[] { "開始遊戲：依目前設定啟動（首次會補齊畫面設定、修正 NVIDIA 著色器堆）。\n\n", "Play: start with the current settings (the first run fills in graphics settings and fixes the NVIDIA shader heap).\n\n", "Играть: запуск с текущими настройками (при первом запуске применяются настройки графики и исправляется куча шейдеров NVIDIA).\n\n", "Jouer : démarrer avec les réglages actuels (le premier lancement complète les réglages graphiques et corrige le tas de shaders NVIDIA).\n\n", "ゲーム開始：現在の設定で起動します（初回は画質設定の補完と NVIDIA シェーダーヒープの修正を行います）。\n\n" };
        d["设置抽屉里可：改 Larp/游戏目录、导出/导入配置、获取游戏本体与更新。\n\n"] = new string[] { "設定抽屜可：修改 Larp/遊戲目錄、匯出/匯入設定、取得遊戲本體與更新。\n\n", "In the Settings drawer: change Larp/game folders, export/import config, get the game files link and updates.\n\n", "В панели «Настройки»: изменить папки Larp/игры, экспорт/импорт настроек, получить файлы игры и обновления.\n\n", "Dans le panneau Réglages : changer les dossiers Larp/jeu, exporter/importer la config, obtenir les fichiers du jeu et les mises à jour.\n\n", "設定パネルでは Larp/ゲームフォルダの変更、設定のエクスポート/インポート、ゲーム本体の入手と更新ができます。\n\n" };
        d["导出：settings.ini（画面）+ controls.ini（按键鼠标）+ options.ini 打包 zip。\n"] = new string[] { "匯出：settings.ini（畫面）+ controls.ini（按鍵滑鼠）+ options.ini 打包成 zip。\n", "Export: packs settings.ini (graphics) + controls.ini (keys/mouse) + options.ini into a zip.\n", "Экспорт: settings.ini (графика) + controls.ini (клавиши/мышь) + options.ini в zip.\n", "Exporter : regroupe settings.ini (graphismes) + controls.ini (touches/souris) + options.ini dans un zip.\n", "エクスポート：settings.ini（画質）+ controls.ini（キー/マウス）+ options.ini を zip にまとめます。\n" };
        d["导入：读取 zip 覆盖（旧文件自动备份），换电脑时用。\n\n"] = new string[] { "匯入：讀取 zip 覆蓋（舊檔自動備份），換電腦時用。\n\n", "Import: read a zip and overwrite (old files backed up automatically). Use when switching PCs.\n\n", "Импорт: читает zip и перезаписывает файлы (старые копируются в .bak). Для переноса на другой ПК.\n\n", "Importer : lit un zip et écrase les fichiers (anciens sauvegardés). Utile pour changer de PC.\n\n", "インポート：zip を読み込んで上書き（旧ファイルは自動バックアップ）。PC 移行時に使います。\n\n" };
        d["游戏内：F10 菜单，F9 帧率面板，F7 第一人称。地图鼠标已关，手柄优先。"] = new string[] { "遊戲內：F10 選單，F9 幀率面板，F7 第一人稱。地圖滑鼠已關，手把優先。", "In game: F10 menu, F9 FPS panel, F7 first person. Map mouse off, gamepad-first.", "В игре: F10 — меню, F9 — панель FPS, F7 — вид от первого лица. Мышь на карте отключена, приоритет геймпада.", "En jeu : F10 menu, F9 panneau FPS, F7 vue subjective. Souris carte désactivée, manette prioritaire.", "ゲーム内：F10 メニュー、F9 フレームレート、F7 一人称。マップのマウス無効、ゲームパッド優先。" };
        d["选择 Larp 文件夹（里面有 bin\\larp.exe 的那个）"] = new string[] { "選擇 Larp 資料夾（裡面有 bin\\larp.exe 的那個）", "Choose the Larp folder (the one containing bin\\larp.exe)", "Выберите папку Larp (в ней должен быть bin\\larp.exe)", "Choisissez le dossier Larp (contenant bin\\larp.exe)", "Larp フォルダを選択（bin\\larp.exe のあるフォルダ）" };
        d["选择游戏根目录（里面有 game_scarlett_master.exe）"] = new string[] { "選擇遊戲根目錄（裡面有 game_scarlett_master.exe）", "Choose the game root folder (containing game_scarlett_master.exe)", "Выберите корневую папку игры (с game_scarlett_master.exe)", "Choisissez le dossier racine du jeu (avec game_scarlett_master.exe)", "ゲームのルートフォルダを選択（game_scarlett_master.exe のあるフォルダ）" };
        d["选择游戏文件夹（里面有 game_scarlett_master.exe 的那个）"] = new string[] { "選擇遊戲資料夾（裡面有 game_scarlett_master.exe 的那個）", "Choose the game folder (containing game_scarlett_master.exe)", "Выберите папку игры (с game_scarlett_master.exe)", "Choisissez le dossier du jeu (avec game_scarlett_master.exe)", "ゲームフォルダを選択（game_scarlett_master.exe のあるフォルダ）" };
        d["这个文件夹里没有 bin\\larp.exe。"] = new string[] { "這個資料夾裡沒有 bin\\larp.exe。", "This folder has no bin\\larp.exe.", "В этой папке нет bin\\larp.exe.", "Ce dossier ne contient pas bin\\larp.exe.", "このフォルダに bin\\larp.exe がありません。" };
        d["这个文件夹里没有 game_scarlett_master.exe。"] = new string[] { "這個資料夾裡沒有 game_scarlett_master.exe。", "This folder has no game_scarlett_master.exe.", "В этой папке нет game_scarlett_master.exe.", "Ce dossier ne contient pas game_scarlett_master.exe.", "このフォルダに game_scarlett_master.exe がありません。" };
        d["游戏目录已设为: "] = new string[] { "遊戲目錄已設為: ", "Game folder set to: ", "Папка игры: ", "Dossier du jeu : ", "ゲームフォルダを設定: " };
        d["Larp 目录已改为: "] = new string[] { "Larp 目錄已改為: ", "Larp folder changed to: ", "Папка Larp изменена на: ", "Dossier Larp changé en : ", "Larp フォルダを変更: " };
        d["游戏目录里没有找到 Larp（bin\\larp.exe）。\n\n"] = new string[] { "遊戲目錄裡沒有找到 Larp（bin\\larp.exe）。\n\n", "Larp (bin\\larp.exe) was not found in the game folder.\n\n", "Larp (bin\\larp.exe) не найден в папке игры.\n\n", "Larp (bin\\larp.exe) introuvable dans le dossier du jeu.\n\n", "ゲームフォルダに Larp（bin\\larp.exe）が見つかりません。\n\n" };
        d["「是」：联网下载并安装 Larp（GitHub FULL 包，自动解压到游戏目录）\n"] = new string[] { "「是」：連線下載並安裝 Larp（GitHub FULL 包，自動解壓縮到遊戲目錄）\n", "Yes: download and install Larp online (GitHub FULL package, auto-extracted into the game folder)\n", "Да: скачать и установить Larp из сети (пакет FULL с GitHub, автоматически распаковывается в папку игры)\n", "Oui : télécharger et installer Larp en ligne (paquet FULL GitHub, extrait dans le dossier du jeu)\n", "はい：Larp をオンラインでダウンロードしてインストール（GitHub FULL パッケージをゲームフォルダへ自動解凍）\n" };
        d["「否」：手动选择已有的 Larp 文件夹\n"] = new string[] { "「否」：手動選擇現有的 Larp 資料夾\n", "No: pick an existing Larp folder manually\n", "Нет: выбрать существующую папку Larp вручную\n", "Non : choisir un dossier Larp existant\n", "いいえ：既存の Larp フォルダを手動で選択\n" };
        d["「取消」：稍后再说"] = new string[] { "「取消」：稍後再說", "Cancel: later", "Отмена: позже", "Annuler : plus tard", "キャンセル：後で" };
        d["将从 GitHub 下载 Larp FULL 包并安装到：\n"] = new string[] { "將從 GitHub 下載 Larp FULL 包並安裝到：\n", "Will download the Larp FULL package from GitHub and install it to:\n", "Будет скачан пакет Larp FULL с GitHub и установлен в:\n", "Le paquet Larp FULL sera téléchargé depuis GitHub et installé dans :\n", "GitHub から Larp FULL パッケージをダウンロードして次にインストールします:\n" };
        d["\n\n继续？（国内网络会自动走代理）"] = new string[] { "\n\n繼續？（國內網路會自動走代理）", "\n\nContinue? (a proxy is used automatically in mainland China)", "\n\nПродолжить? (в Китае автоматически используется прокси)", "\n\nContinuer ? (proxy automatique en Chine)", "\n\n続行しますか？（中国本土では自動的にプロキシを使用）" };
        d["正在获取 Larp 最新版本…"] = new string[] { "正在取得 Larp 最新版本…", "Getting the latest Larp version…", "Получение последней версии Larp…", "Obtention de la dernière version de Larp…", "Larp の最新版を取得中…" };
        d["正在下载 Larp "] = new string[] { "正在下載 Larp ", "Downloading Larp ", "Скачивание Larp ", "Téléchargement de Larp ", "Larp をダウンロード中 " };
        d["正在解压安装 Larp…"] = new string[] { "正在解壓縮安裝 Larp…", "Extracting and installing Larp…", "Распаковка и установка Larp…", "Extraction et installation de Larp…", "Larp を解凍してインストール中…" };
        d["Larp 已安装到: "] = new string[] { "Larp 已安裝到: ", "Larp installed to: ", "Larp установлен в: ", "Larp installé dans : ", "Larp をインストールしました: " };
        d["安装失败："] = new string[] { "安裝失敗：", "Install failed: ", "Ошибка установки: ", "Échec de l installation : ", "インストール失敗：" };
        d["安装 Larp 失败："] = new string[] { "安裝 Larp 失敗：", "Failed to install Larp: ", "Не удалось установить Larp: ", "Échec de l installation de Larp : ", "Larp のインストールに失敗:" };
        d["\n\n可手动下载 FULL 包解压到游戏目录，再在设置里选择 Larp 目录。"] = new string[] { "\n\n可手動下載 FULL 包解壓縮到遊戲目錄，再在設定裡選擇 Larp 目錄。", "\n\nYou can also download the FULL package manually, extract it into the game folder and pick the Larp folder in Settings.", "\n\nМожно вручную скачать пакет FULL, распаковать его в папку игры и указать папку Larp в настройках.", "\n\nVous pouvez aussi télécharger le paquet FULL, l extraire dans le dossier du jeu et choisir le dossier Larp dans Réglages.", "\n\nFULL パッケージを手動でダウンロードしてゲームフォルダに解凍し、設定で Larp フォルダを選択することもできます。" };
        d["游戏正在运行，请先退出游戏。"] = new string[] { "遊戲正在執行，請先退出遊戲。", "The game is running — please quit it first.", "Игра запущена — сначала закройте её.", "Le jeu est en cours d exécution — quittez-le d abord.", "ゲームが実行中です。先に終了してください。" };
        d["游戏正在运行，请先退出游戏再更新。"] = new string[] { "遊戲正在執行，請先退出遊戲再更新。", "The game is running — quit it before updating.", "Игра запущена — закройте её перед обновлением.", "Le jeu est en cours — quittez-le avant la mise à jour.", "ゲームが実行中です。終了してから更新してください。" };
        d["游戏正在运行，请先退出游戏再更新（bin\\larp.exe 被占用无法覆盖）。"] = new string[] { "遊戲正在執行，請先退出遊戲再更新（bin\\larp.exe 被佔用無法覆蓋）。", "The game is running — quit it before updating (bin\\larp.exe is locked).", "Игра запущена — закройте её перед обновлением (bin\\larp.exe занят).", "Le jeu est en cours — quittez-le avant la mise à jour (bin\\larp.exe verrouillé).", "ゲームが実行中です。終了してから更新してください（bin\\larp.exe が使用中）。" };
        d["还没有指定有效的游戏目录，请打开右上角「设置」选择。"] = new string[] { "尚未指定有效的遊戲目錄，請開啟右上角「設定」選擇。", "No valid game folder is set. Open Settings (top right) to choose one.", "Не задана папка игры. Откройте «Настройки» справа вверху.", "Aucun dossier de jeu valide. Ouvrez Réglages (en haut à droite).", "有効なゲームフォルダが未設定です。右上の「設定」で選択してください。" };
        d["启动游戏…（F9 帧率面板，F10 设置）"] = new string[] { "啟動遊戲…（F9 幀率面板，F10 設定）", "Starting game… (F9 FPS panel, F10 settings)", "Запуск игры… (F9 — панель FPS, F10 — настройки)", "Lancement du jeu… (F9 panneau FPS, F10 réglages)", "ゲームを起動中…（F9 フレームレート、F10 設定）" };
        d["游戏已退出（exit code "] = new string[] { "遊戲已結束（exit code ", "Game exited (exit code ", "Игра завершилась (exit code ", "Jeu terminé (exit code ", "ゲーム終了（exit code " };
        d["启动失败: "] = new string[] { "啟動失敗: ", "Launch failed: ", "Ошибка запуска: ", "Échec du lancement : ", "起動失敗: " };
        d["已导出 "] = new string[] { "已匯出 ", "Exported ", "Экспортировано ", "Exporté ", "エクスポートしました " };
        d["个配置文件: "] = new string[] { "個設定檔: ", "config files: ", "файлов настроек: ", "fichiers de config : ", "個の設定ファイル: " };
        d["导出失败。"] = new string[] { "匯出失敗。", "Export failed.", "Ошибка экспорта.", "Échec de l export.", "エクスポートに失敗しました。" };
        d["已导入 "] = new string[] { "已匯入 ", "Imported ", "Импортировано ", "Importé ", "インポートしました " };
        d["个配置文件（旧文件备份 .bak-时间），重启游戏生效。"] = new string[] { "個設定檔（舊檔備份 .bak-時間），重新啟動遊戲生效。", "config files (old files backed up as .bak-time). Restart the game to apply.", "файлов настроек (старые сохранены как .bak-время). Перезапустите игру.", "fichiers de config (anciens sauvegardés en .bak-temps). Redémarrez le jeu.", "個の設定ファイル（旧ファイルは .bak-時刻でバックアップ）。ゲームを再起動すると反映されます。" };
        d["导入失败。"] = new string[] { "匯入失敗。", "Import failed.", "Ошибка импорта.", "Échec de l import.", "インポートに失敗しました。" };
        d["已覆盖 "] = new string[] { "已覆蓋 ", "Overwrote ", "Перезаписано ", "Écrasé ", "上書きしました " };
        d["个文件"] = new string[] { "個檔案", "files", "файлов", "fichiers", "個のファイル" };
        d["更新包里没有 bin\\larp.exe，可能不是完整的 Larp UPDATE 包。"] = new string[] { "更新包裡沒有 bin\\larp.exe，可能不是完整的 Larp UPDATE 包。", "The package has no bin\\larp.exe — it may not be a complete Larp UPDATE package.", "В пакете нет bin\\larp.exe — возможно, это не полный пакет Larp UPDATE.", "Le paquet ne contient pas bin\\larp.exe — ce n est peut-être pas un paquet Larp UPDATE complet.", "パッケージに bin\\larp.exe がありません。完全な Larp UPDATE パッケージではない可能性があります。" };
        d["更新完成："] = new string[] { "更新完成：", "Update complete: ", "Обновление завершено: ", "Mise à jour terminée : ", "更新完了：" };
        d["已更新到 "] = new string[] { "已更新至 ", "Updated to ", "Обновлено до ", "Mis à jour vers ", "更新しました: " };
        d["（配置类旧文件已备份 .bak-时间）"] = new string[] { "（設定類舊檔已備份 .bak-時間）", "(old config files backed up as .bak-time)", "(старые файлы настроек сохранены как .bak-время)", "(anciens fichiers de config sauvegardés en .bak-temps)", "（旧設定ファイルは .bak-時刻でバックアップ済み）" };
        d["），重启游戏生效"] = new string[] { "），重新啟動遊戲生效", "). Restart the game to apply.", "). Перезапустите игру.", "). Redémarrez le jeu.", "）。ゲームを再起動すると反映されます。" };
        d["更新 Larp"] = new string[] { "更新 Larp", "Update Larp", "Обновление Larp", "Mettre à jour Larp", "Larp を更新" };
        d["本地版本："] = new string[] { "本機版本：", "Local version: ", "Локальная версия: ", "Version locale : ", "ローカル版：" };
        d["最新版本：未检查"] = new string[] { "最新版本：未檢查", "Latest version: not checked", "Последняя версия: не проверялась", "Dernière version : non vérifiée", "最新版：未確認" };
        d["最新版本："] = new string[] { "最新版本：", "Latest version: ", "Последняя версия: ", "Dernière version : ", "最新版：" };
        d["检查更新"] = new string[] { "檢查更新", "Check for updates", "Проверить обновления", "Vérifier les mises à jour", "更新を確認" };
        d["下载并安装"] = new string[] { "下載並安裝", "Download and install", "Скачать и установить", "Télécharger et installer", "ダウンロードしてインストール" };
        d["选择本机 UPDATE 包…"] = new string[] { "選擇本機 UPDATE 包…", "Choose local UPDATE package…", "Выбрать локальный пакет UPDATE…", "Choisir un paquet UPDATE local…", "ローカルの UPDATE パッケージを選択…" };
        d["关闭"] = new string[] { "關閉", "Close", "Закрыть", "Fermer", "閉じる" };
        d["国内网络会自动尝试 GitHub 代理：gh-proxy.com / ghproxy.net / ghfast.top"] = new string[] { "國內網路會自動嘗試 GitHub 代理：gh-proxy.com / ghproxy.net / ghfast.top", "A GitHub proxy is tried automatically in mainland China: gh-proxy.com / ghproxy.net / ghfast.top", "В Китае автоматически пробуются прокси GitHub: gh-proxy.com / ghproxy.net / ghfast.top", "Un proxy GitHub est essayé automatiquement en Chine : gh-proxy.com / ghproxy.net / ghfast.top", "中国本土では GitHub プロキシを自動試行：gh-proxy.com / ghproxy.net / ghfast.top" };
        d["也可以从浏览器/网盘下载 Larp 的 UPDATE zip，再用左边「选择本机 UPDATE 包」离线覆盖。"] = new string[] { "也可以從瀏覽器/網盤下載 Larp 的 UPDATE zip，再用左邊「選擇本機 UPDATE 包」離線覆蓋。", "You can also download the Larp UPDATE zip in a browser or cloud drive and apply it with \"Choose local UPDATE package\".", "Можно также скачать zip UPDATE через браузер или облако и применить его кнопкой «Выбрать локальный пакет UPDATE».", "Vous pouvez aussi télécharger le zip UPDATE dans un navigateur ou le cloud puis l appliquer avec « Choisir un paquet UPDATE local ».", "ブラウザやクラウドから Larp の UPDATE zip をダウンロードし、「ローカルの UPDATE パッケージを選択」で適用することもできます。" };
        d["正在检查 github.com/larpcity/larp 最新 release …"] = new string[] { "正在檢查 github.com/larpcity/larp 最新 release …", "Checking the latest release of github.com/larpcity/larp …", "Проверка последнего релиза github.com/larpcity/larp …", "Vérification de la dernière version de github.com/larpcity/larp …", "github.com/larpcity/larp の最新リリースを確認中…" };
        d["（未找到 UPDATE zip 资产）"] = new string[] { "（未找到 UPDATE zip 資產）", "(no UPDATE zip asset found)", "(пакет UPDATE zip не найден)", "(aucune archive UPDATE trouvée)", "（UPDATE zip アセットが見つかりません）" };
        d["当前已是最新版本（"] = new string[] { "目前已是最新版本（", "Already up to date (", "Уже установлена последняя версия (", "Déjà à jour (", "既に最新版です（" };
        d["发现新版本 "] = new string[] { "發現新版本 ", "New version found: ", "Найдена новая версия: ", "Nouvelle version trouvée : ", "新しいバージョンが見つかりました: " };
        d["（本地 "] = new string[] { "（本機 ", "(local ", "(локально ", "(local ", "（ローカル " };
        d["），点「下载并安装」。"] = new string[] { "），點「下載並安裝」。", ") — click \"Download and install\".", ") — нажмите «Скачать и установить».", ") — cliquez sur « Télécharger et installer ».", "）。「ダウンロードしてインストール」を押してください。" };
        d["，但该 release 里没有 UPDATE zip。"] = new string[] { "，但該 release 裡沒有 UPDATE zip。", ", but this release has no UPDATE zip.", ", но в этом релизе нет UPDATE zip.", ", mais cette version n a pas d archive UPDATE.", "。ただしこのリリースには UPDATE zip がありません。" };
        d["检查失败："] = new string[] { "檢查失敗：", "Check failed: ", "Ошибка проверки: ", "Échec de la vérification : ", "確認に失敗：" };
        d["开始下载："] = new string[] { "開始下載：", "Downloading: ", "Скачивание: ", "Téléchargement : ", "ダウンロード開始：" };
        d["下载中（大文件可能需要几分钟）…"] = new string[] { "下載中（大檔案可能需要幾分鐘）…", "Downloading (large files may take a few minutes)…", "Скачивание (большие файлы могут занять несколько минут)…", "Téléchargement (les gros fichiers peuvent prendre quelques minutes)…", "ダウンロード中（大きなファイルは数分かかることがあります）…" };
        d["下载完成 "] = new string[] { "下載完成 ", "Downloaded ", "Загружено ", "Téléchargé ", "ダウンロード完了 " };
        d["MB，开始覆盖…"] = new string[] { "MB，開始覆蓋…", "MB, applying…", "МБ, применяю…", "Mo, application…", "MB、適用中…" };
        d["更新到 "] = new string[] { "更新至 ", "Updated to ", "Обновлено до ", "Mis à jour vers ", "更新先 " };
        d["重启游戏/启动器后生效。"] = new string[] { "重新啟動遊戲/啟動器後生效。", "Restart the game or the launcher to apply.", "Перезапустите игру или лаунчер.", "Redémarrez le jeu ou le lanceur.", "ゲームまたはランチャーを再起動すると反映されます。" };
        d["开始用本机包覆盖："] = new string[] { "開始用本機包覆蓋：", "Applying local package: ", "Применяю локальный пакет: ", "Application du paquet local : ", "ローカルパッケージを適用:" };
        d["连不上 GitHub（直连和代理都失败）。"] = new string[] { "連不上 GitHub（直連和代理都失敗）。", "Cannot reach GitHub (direct and proxies failed).", "Не удаётся подключиться к GitHub (прямое подключение и прокси не работают).", "Impossible de joindre GitHub (direct et proxys échoués).", "GitHub に接続できません（直結・プロキシとも失敗）。" };
        d["连不上 GitHub（直连和代理都失败）。请用「选择本机 UPDATE 包」离线更新。"] = new string[] { "連不上 GitHub（直連和代理都失敗）。請用「選擇本機 UPDATE 包」離線更新。", "Cannot reach GitHub (direct and proxies failed). Use \"Choose local UPDATE package\" for an offline update.", "Не удаётся подключиться к GitHub. Используйте «Выбрать локальный пакет UPDATE» для офлайн-обновления.", "Impossible de joindre GitHub. Utilisez « Choisir un paquet UPDATE local » pour une mise à jour hors ligne.", "GitHub に接続できません。「ローカルの UPDATE パッケージを選択」でオフライン更新してください。" };
        d["GitHub 返回内容无法解析（可能被代理改写）。"] = new string[] { "GitHub 回傳內容無法解析（可能被代理改寫）。", "Cannot parse the GitHub response (a proxy may have altered it).", "Не удалось разобрать ответ GitHub (возможно, прокси его изменил).", "Réponse GitHub illisible (proxy ?).", "GitHub の応答を解析できません（プロキシにより改変された可能性）。" };
        d["GitHub 返回内容无法解析。"] = new string[] { "GitHub 回傳內容無法解析。", "Cannot parse the GitHub response.", "Не удалось разобрать ответ GitHub.", "Réponse GitHub illisible.", "GitHub の応答を解析できません。" };
        d["这个 release 里没有 zip 资产。"] = new string[] { "這個 release 裡沒有 zip 資產。", "This release has no zip asset.", "В этом релизе нет zip-файлов.", "Cette version n a pas d archive zip.", "このリリースには zip アセットがありません。" };
        d["FULL 包里没有 bin\\larp.exe。"] = new string[] { "FULL 包裡沒有 bin\\larp.exe。", "The FULL package has no bin\\larp.exe.", "В пакете FULL нет bin\\larp.exe.", "Le paquet FULL ne contient pas bin\\larp.exe.", "FULL パッケージに bin\\larp.exe がありません。" };
        d["下载失败：GitHub 直连和所有代理都不通。"] = new string[] { "下載失敗：GitHub 直連和所有代理都不通。", "Download failed: GitHub direct and all proxies are unreachable.", "Ошибка загрузки: GitHub и все прокси недоступны.", "Échec du téléchargement : GitHub et tous les proxys injoignables.", "ダウンロード失敗：GitHub 直結と全プロキシが利用不可。" };
        d["下载失败："] = new string[] { "下載失敗：", "Download failed: ", "Ошибка загрузки: ", "Échec du téléchargement : ", "ダウンロード失敗：" };
        d["更新失败："] = new string[] { "更新失敗：", "Update failed: ", "Ошибка обновления: ", "Échec de la mise à jour : ", "更新失敗：" };
        d["未知"] = new string[] { "未知", "unknown", "неизвестно", "inconnue", "不明" };
        d["失败。"] = new string[] { "失敗。", "failed.", "ошибка.", "échec.", "失敗しました。" };
        d["正在更新…"] = new string[] { "正在更新…", "Updating…", "Обновление…", "Mise à jour…", "更新中…" };
        d["正在安装…"] = new string[] { "正在安裝…", "Installing…", "Установка…", "Installation…", "インストール中…" };
        d["获取游戏本体"] = new string[] { "取得遊戲本體", "Get game files", "Получить файлы игры", "Obtenir les fichiers du jeu", "ゲーム本体を取得" };
        d["已在浏览器打开夸克网盘（pan.quark.cn），提取码 37LA 已复制到剪贴板。"] = new string[] { "已在瀏覽器開啟夸克網盤（pan.quark.cn），提取碼 37LA 已複製到剪貼簿。", "Opened the Quark drive link in your browser (pan.quark.cn). Code 37LA copied to clipboard.", "Ссылка на Quark открыта в браузере (pan.quark.cn). Код 37LA скопирован.", "Lien Quark ouvert dans le navigateur (pan.quark.cn). Code 37LA copié.", "ブラウザで Quark のリンクを開きました（pan.quark.cn）。コード 37LA をコピーしました。" };
        d["确定"] = new string[] { "確定", "OK", "ОК", "OK", "OK" };
        d["是"] = new string[] { "是", "Yes", "Да", "Oui", "はい" };
        d["否"] = new string[] { "否", "No", "Нет", "Non", "いいえ" };
        d["取消"] = new string[] { "取消", "Cancel", "Отмена", "Annuler", "キャンセル" };
        d["游戏运行中，先退出游戏。"] = new string[] { "遊戲執行中，請先退出遊戲。", "The game is running - quit it first.", "Игра запущена - сначала закройте её.", "Le jeu est en cours - quittez-le d abord.", "ゲーム実行中です。先に終了してください。" };
        d["本机配置"] = new string[] { "本機配置", "This PC", "Этот компьютер", "Cet ordinateur", "この PC" };
        d["显卡"] = new string[] { "顯示卡", "Graphics card", "Видеокарта", "Carte graphique", "グラフィック" };
        d["处理器"] = new string[] { "處理器", "Processor", "Процессор", "Processeur", "プロセッサ" };
        d["系统内存"] = new string[] { "系統記憶體", "System memory", "ОЗУ", "Mémoire système", "メモリ" };
        d["显存"] = new string[] { "顯示記憶體", "VRAM", "Видеопамять", "VRAM", "VRAM" };
        d["系统"] = new string[] { "系統", "System", "Система", "Système", "システム" };
        d["存档管理"] = new string[] { "存檔管理", "Save manager", "Менеджер сохранений", "Gestionnaire de sauvegardes", "セーブ管理" };
        d["重新扫描"] = new string[] { "重新掃描", "Rescan", "Обновить", "Actualiser", "再スキャン" };
        d["加载到 Larp"] = new string[] { "載入到 Larp", "Load into Larp", "Загрузить в Larp", "Charger dans Larp", "Larp に読み込む" };
        d["导出选中"] = new string[] { "匯出選取", "Export selected", "Экспорт выбранного", "Exporter la sélection", "選択をエクスポート" };
        d["导入并加载"] = new string[] { "匯入並載入", "Import and load", "Импорт и загрузка", "Importer et charger", "インポートして読み込む" };
        d["当前存档"] = new string[] { "目前存檔", "Current save", "Текущее сохранение", "Sauvegarde actuelle", "現在のセーブ" };
        d["备份存档"] = new string[] { "備份存檔", "Backup save", "Резервная копия", "Sauvegarde de secours", "バックアップ" };
        d["名称"] = new string[] { "名稱", "Name", "Имя", "Nom", "名前" };
        d["类型"] = new string[] { "類型", "Type", "Тип", "Type", "種類" };
        d["修改时间"] = new string[] { "修改時間", "Modified", "Изменено", "Modifié", "更新日時" };
        d["大小"] = new string[] { "大小", "Size", "Размер", "Taille", "サイズ" };
        d["文件数"] = new string[] { "檔案數", "Files", "Файлов", "Fichiers", "ファイル数" };
        d["正在扫描存档…"] = new string[] { "正在掃描存檔…", "Scanning saves…", "Поиск сохранений…", "Recherche des sauvegardes…", "セーブをスキャン中…" };
        d["没有找到存档"] = new string[] { "沒有找到存檔", "No saves found", "Сохранения не найдены", "Aucune sauvegarde trouvée", "セーブが見つかりません" };
        d["游戏正在运行，请先退出游戏再操作存档。"] = new string[] { "遊戲正在執行，請先退出遊戲再操作存檔。", "The game is running - quit it before touching saves.", "Игра запущена - сначала закройте её.", "Le jeu est en cours - quittez-le avant de toucher aux sauvegardes.", "ゲーム実行中です。先に終了してください。" };
        d["已加载存档："] = new string[] { "已載入存檔：", "Save loaded: ", "Сохранение загружено: ", "Sauvegarde chargée : ", "セーブを読み込みました: " };
        d["已导出到："] = new string[] { "已匯出到：", "Exported to: ", "Экспортировано в: ", "Exporté vers : ", "エクスポート先: " };
        d["导入失败："] = new string[] { "匯入失敗：", "Import failed: ", "Ошибка импорта: ", "Échec de l import : ", "インポート失敗：" };
        d["本软件完全免费开源。若你已向第三方付费，请向收款方或平台追讨，必要时报警。谨防上当受骗。"] = new string[] { "本軟體完全免費開源。若你已向第三方付費，請向收款方或平台追討，必要時報警。謹防上當受騙。", "This software is completely free and open source. If you paid a third party for it, seek a refund from the seller or platform, and report it to the police if necessary. Do not be scammed.", "Программа полностью бесплатна и открыта. Если вы заплатили третьей стороне, требуйте возврат у продавца или платформы, при необходимости обратитесь в полицию. Не дайте себя обмануть.", "Ce logiciel est entierement gratuit et open source. Si vous avez paye un tiers, demandez un remboursement au vendeur ou a la plateforme, et signalez-le a la police si necessaire. Ne vous faites pas arnaquer.", "本ソフトは完全無料・オープンソースです。第三者に支払った場合は販売者またはプラットフォームに返金を求め、必要なら警察に通報してください。詐欺にご注意ください。" };
        d["GitHub 发布页"] = new string[] { "GitHub 發佈頁", "GitHub releases", "Релизы GitHub", "Versions GitHub", "GitHub リリース" };
        d["最新版本下载"] = new string[] { "最新版本下載", "Latest release", "Последний релиз", "Derniere version", "最新版ダウンロード" };
        d["不再提示"] = new string[] { "不再提示", "Do not show again", "Больше не показывать", "Ne plus afficher", "今後表示しない" };
        d["轮播"] = new string[] { "輪播", "Slideshow", "Слайд-шоу", "Diaporama", "スライドショー" };
        d["背景"] = new string[] { "背景", "Background", "Фон", "Fond", "背景" };
        d["背景选择"] = new string[] { "背景選擇", "Choose background", "Выбор фона", "Choisir un fond", "背景を選択" };
        d["来源"] = new string[] { "來源", "Source", "Источник", "Source", "ソース" };
        d["添加位置"] = new string[] { "新增位置", "Add location", "Добавить путь", "Ajouter un emplacement", "場所を追加" };
        d["选择存档文件夹"] = new string[] { "選擇存檔資料夾", "Choose the save folder", "Выберите папку сохранений", "Choisir le dossier de sauvegarde", "セーブフォルダーを選択" };
        d["自定义"] = new string[] { "自訂", "Custom", "Другой", "Personnalisé", "カスタム" };
        d["存档"] = new string[] { "存檔", "Save", "Сохранение", "Sauvegarde", "セーブ" };
        d["存档位置"] = new string[] { "存檔位置", "Save locations", "Расположения сохранений", "Emplacements des sauvegardes", "セーブの場所" };
        d["正在自动搜索存档位置…"] = new string[] { "正在自動搜尋存檔位置…", "Auto-searching for save locations…", "Автопоиск расположений сохранений…", "Recherche automatique des sauvegardes…", "セーブ位置を自動検索中…" };
        d["自动发现"] = new string[] { "自動發現", "Auto-discovered", "Найдено автоматически", "Découvert", "自動検出" };
        d["安装 DLSS"] = new string[] { "安裝 DLSS", "Install DLSS", "Установить DLSS", "Installer DLSS", "DLSS をインストール" };
        d["更新 DLSS"] = new string[] { "更新 DLSS", "Update DLSS", "Обновить DLSS", "Mettre à jour DLSS", "DLSS を更新" };
        d["正在获取 DLSS 最新版本…"] = new string[] { "正在取得 DLSS 最新版本…", "Fetching latest DLSS…", "Получение последней версии DLSS…", "Recherche de la dernière version de DLSS…", "最新の DLSS を取得中…" };
        d["正在下载 DLSS"] = new string[] { "正在下載 DLSS", "Downloading DLSS", "Загрузка DLSS", "Téléchargement de DLSS", "DLSS をダウンロード中" };
        d["正在解压 DLSS…"] = new string[] { "正在解壓 DLSS…", "Extracting DLSS…", "Распаковка DLSS…", "Extraction de DLSS…", "DLSS を解凍中…" };
        d["正在安装 DLSS…"] = new string[] { "正在安裝 DLSS…", "Installing DLSS…", "Установка DLSS…", "Installation de DLSS…", "DLSS をインストール中…" };
        d["DLSS 已更新到"] = new string[] { "DLSS 已更新至", "DLSS updated to", "DLSS обновлён до", "DLSS mis à jour vers", "DLSS を更新しました" };
        d["DLSS 安装失败："] = new string[] { "DLSS 安裝失敗：", "DLSS install failed:", "Ошибка установки DLSS:", "Échec de l'installation de DLSS :", "DLSS のインストールに失敗:" };
        d["游戏正在运行，请先退出游戏再安装 DLSS。"] = new string[] { "遊戲正在執行，請先退出遊戲再安裝 DLSS。", "The game is running. Exit it before installing DLSS.", "Игра запущена. Закройте игру перед установкой DLSS.", "Le jeu est en cours d'exécution. Quittez-le avant d'installer DLSS.", "ゲームが実行中です。終了してから DLSS をインストールしてください。" };
        d["DLSS 未安装"] = new string[] { "未安裝 DLSS", "DLSS not installed", "DLSS не установлен", "DLSS non installé", "DLSS 未インストール" };
        d["DLSS 已是最新"] = new string[] { "DLSS 已是最新", "DLSS is up to date", "DLSS актуален", "DLSS est à jour", "DLSS は最新です" };
        d["DLSS 有更新"] = new string[] { "DLSS 有更新", "DLSS update available", "Доступно обновление DLSS", "Mise à jour DLSS disponible", "DLSS の更新があります" };
        d["DLSS 已安装"] = new string[] { "DLSS 已安裝", "DLSS installed", "DLSS установлен", "DLSS installé", "DLSS インストール済み" };
        d["游戏"] = new string[] { "遊戲", "Game", "Игра", "Jeu", "ゲーム" };
        d["更新启动器"] = new string[] { "更新啟動器", "Update Launcher", "Обновить лаунчер", "Mettre à jour le launcher", "ランチャーを更新" };
        d["正在更新启动器…"] = new string[] { "正在更新啟動器…", "Updating launcher…", "Обновление лаунчера…", "Mise à jour du launcher…", "ランチャーを更新中…" };
        d["正在下载启动器"] = new string[] { "正在下載啟動器", "Downloading launcher", "Загрузка лаунчера", "Téléchargement du launcher", "ランチャーをダウンロード中" };
        d["启动器有更新"] = new string[] { "啟動器有更新", "Launcher update available", "Доступно обновление лаунчера", "Mise à jour du launcher disponible", "ランチャーの更新があります" };
        d["启动器已是最新"] = new string[] { "啟動器已是最新", "Launcher is up to date", "Лаунчер актуален", "Le launcher est à jour", "ランチャーは最新です" };
        d["启动器更新失败："] = new string[] { "啟動器更新失敗：", "Launcher update failed:", "Ошибка обновления лаунчера:", "Échec de la mise à jour du launcher :", "ランチャーの更新に失敗:" };
        d["启动器已是最新版本"] = new string[] { "啟動器已是最新版本", "The launcher is already up to date", "Лаунчер уже обновлён", "Le launcher est déjà à jour", "ランチャーは最新です" };
        d["包含 RC 版本"] = new string[] { "包含 RC 版本", "Include RC builds", "Включать RC-сборки", "Inclure les versions RC", "RC 版を含める" };
        d["开"] = new string[] { "開", "On", "Вкл.", "Activé", "オン" };
        d["关"] = new string[] { "關", "Off", "Выкл.", "Désactivé", "オフ" };
        return d;
    }
}
