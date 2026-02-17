using System.Text.Json;

namespace DiscordRichPresenceMonitor;

/// <summary>
/// アプリケーション設定を管理するクラス
/// </summary>
public class AppSettings
{
    /// <summary>
    /// 監視対象ごとの設定ルール
    /// </summary>
    public List<ProcessRule> Rules { get; set; } = new();

    /// <summary>
    /// 旧形式: 監視するプロセス名（拡張子なし）
    /// </summary>
    public string ProcessName { get; set; } = "";

    /// <summary>
    /// 旧形式: Discord Rich Presenceに表示するゲームタイトル
    /// </summary>
    public string GameTitle { get; set; } = "";

    /// <summary>
    /// Discord Application ID
    /// </summary>
    public string DiscordApplicationId { get; set; } = "1473260623159627932";

    /// <summary>
    /// Rich PresenceのStateに表示する会社名
    /// </summary>
    public string CompanyName { get; set; } = "";

    /// <summary>
    /// 設定ファイルのパス
    /// </summary>
    private static string SettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "NovelGameDiscordRichPresence",
        "settings.json"
    );

    private static string LegacySettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DiscordRichPresenceMonitor",
        "settings.json"
    );

    /// <summary>
    /// 設定ファイルを読み込む
    /// </summary>
    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                var json = File.ReadAllText(SettingsFilePath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                return (settings ?? new AppSettings()).Normalize();
            }

            if (File.Exists(LegacySettingsFilePath))
            {
                var legacyJson = File.ReadAllText(LegacySettingsFilePath);
                var legacySettings = JsonSerializer.Deserialize<AppSettings>(legacyJson);
                var normalized = (legacySettings ?? new AppSettings()).Normalize();
                normalized.Save();
                return normalized;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"設定ファイルの読み込みに失敗しました: {ex.Message}", 
                "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        return new AppSettings();
    }

    /// <summary>
    /// 設定ファイルを保存する
    /// </summary>
    public void Save()
    {
        try
        {
            Normalize();

            var directory = Path.GetDirectoryName(SettingsFilePath);
            if (directory != null && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(SettingsFilePath, json);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"設定ファイルの保存に失敗しました: {ex.Message}", 
                "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 設定が有効かどうか
    /// </summary>
    public bool IsValid()
    {
        return !string.IsNullOrWhiteSpace(DiscordApplicationId) &&
               Rules.Any(rule => rule.IsValid());
    }

    /// <summary>
    /// 設定内容を正規化し、旧形式から移行する
    /// </summary>
    public AppSettings Normalize()
    {
        Rules ??= new List<ProcessRule>();

        if (Rules.Count == 0 && !string.IsNullOrWhiteSpace(ProcessName))
        {
            Rules.Add(new ProcessRule
            {
                ProcessName = ProcessName.Trim(),
                DisplayName = string.IsNullOrWhiteSpace(GameTitle) ? ProcessName.Trim() : GameTitle.Trim(),
                LargeImageKey = "game_icon"
            });
        }

        Rules = Rules
            .Where(rule => rule != null)
            .Select(rule => rule.Normalize())
            .Where(rule => rule.IsValid())
            .ToList();

        DiscordApplicationId = DiscordApplicationId?.Trim() ?? "";
        CompanyName = CompanyName?.Trim() ?? "";

        if (Rules.Count > 0)
        {
            ProcessName = Rules[0].ProcessName;
            GameTitle = Rules[0].DisplayName;
        }

        return this;
    }
}

/// <summary>
/// 監視対象ごとの表示設定
/// </summary>
public class ProcessRule
{
    public string ProcessName { get; set; } = "";

    public string DisplayName { get; set; } = "";

    public string BrandName { get; set; } = "";

    public string LargeImageKey { get; set; } = "";

    public string SmallImageKey { get; set; } = "";

    public List<PresenceButtonSetting> Buttons { get; set; } = new();

    public ProcessRule Normalize()
    {
        ProcessName = ProcessName?.Trim() ?? "";
        DisplayName = DisplayName?.Trim() ?? "";
        BrandName = BrandName?.Trim() ?? "";
        LargeImageKey = LargeImageKey?.Trim() ?? "";
        SmallImageKey = SmallImageKey?.Trim() ?? "";

        Buttons ??= new List<PresenceButtonSetting>();
        Buttons = Buttons
            .Where(button => button != null)
            .Select(button => button.Normalize())
            .Take(2)
            .ToList();

        return this;
    }

    public bool IsValid()
    {
        return !string.IsNullOrWhiteSpace(ProcessName);
    }
}

/// <summary>
/// Rich Presenceボタン設定
/// </summary>
public class PresenceButtonSetting
{
    public string Label { get; set; } = "";

    public string Url { get; set; } = "";

    public PresenceButtonSetting Normalize()
    {
        Label = Label?.Trim() ?? "";
        Url = Url?.Trim() ?? "";
        return this;
    }

    public bool IsValid()
    {
        if (string.IsNullOrWhiteSpace(Label) || string.IsNullOrWhiteSpace(Url))
        {
            return false;
        }

        return Uri.TryCreate(Url, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
