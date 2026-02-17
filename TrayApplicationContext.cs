namespace DiscordRichPresenceMonitor;

/// <summary>
/// タスクトレイに常駐するアプリケーションコンテキスト
/// </summary>
public class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly ProcessMonitor _processMonitor;
    private DiscordManager? _discordManager;
    private AppSettings _settings;
    private readonly Form _hiddenForm;
    private DateTime _presenceStartedAt = DateTime.MinValue;

    public TrayApplicationContext()
    {
        _settings = AppSettings.Load();
        _processMonitor = new ProcessMonitor();

        // タスクバーに表示するための非表示フォームを作成
        _hiddenForm = new Form
        {
            Width = 0,
            Height = 0,
            ShowInTaskbar = true,
            FormBorderStyle = FormBorderStyle.FixedToolWindow,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-10000, -10000),
            Text = "NovelGameDiscordRichPresence"
        };
        _hiddenForm.Show();
        _hiddenForm.Hide();

        // タスクトレイアイコンの設定
        _trayIcon = new NotifyIcon
        {
            Text = "NovelGameDiscordRichPresence",
            Visible = true,
            ContextMenuStrip = CreateContextMenu()
        };

        // アイコンを設定
        var iconPath = Path.Combine(AppContext.BaseDirectory, "app.ico");
        if (File.Exists(iconPath))
        {
            _trayIcon.Icon = new Icon(iconPath);
        }
        else
        {
            _trayIcon.Icon = SystemIcons.Application;
        }

        // プロセス監視イベントの設定
        _processMonitor.ProcessStarted += ProcessMonitor_ProcessStarted;
        _processMonitor.ProcessStopped += ProcessMonitor_ProcessStopped;

        // 初期化
        if (_settings.IsValid())
        {
            InitializeDiscordAndMonitor();
        }
        else
        {
            // 設定が無効な場合は設定ダイアログを表示
            ShowSettingsDialog();
        }
    }

    /// <summary>
    /// コンテキストメニューを作成
    /// </summary>
    private ContextMenuStrip CreateContextMenu()
    {
        var menu = new ContextMenuStrip();

        var settingsMenuItem = new ToolStripMenuItem("設定");
        settingsMenuItem.Click += (s, e) => ShowSettingsDialog();

        var exitMenuItem = new ToolStripMenuItem("終了");
        exitMenuItem.Click += (s, e) => ExitApplication();

        menu.Items.Add(settingsMenuItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitMenuItem);

        return menu;
    }

    /// <summary>
    /// 設定ダイアログを表示
    /// </summary>
    private void ShowSettingsDialog()
    {
        using var dialog = new SettingsDialog(_settings);
        
        // 非表示フォームを一時的に表示してダイアログの親にする
        _hiddenForm.Visible = true;
        var result = dialog.ShowDialog(_hiddenForm);
        _hiddenForm.Visible = false;
        
        if (result == DialogResult.OK)
        {
            _settings = dialog.Settings;
            _settings.Save();

            // Discord RPCとプロセス監視を再初期化
            _discordManager?.Dispose();
            InitializeDiscordAndMonitor();
        }
        else if (!_settings.IsValid())
        {
            // 設定が無効なまま閉じられた場合は終了
            MessageBox.Show(
                "有効な設定がないため、アプリケーションを終了します。",
                "設定が必要",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
            ExitApplication();
        }
    }

    /// <summary>
    /// Discord RPCとプロセス監視を初期化
    /// </summary>
    private void InitializeDiscordAndMonitor()
    {
        if (!_settings.IsValid())
        {
            return;
        }

        // Discord Manager初期化
        _discordManager = new DiscordManager();
        
        if (!_discordManager.Initialize(_settings.DiscordApplicationId))
        {
            _discordManager.Dispose();
            _discordManager = null;
            return;
        }

        // プロセス監視開始
        _processMonitor.SetProcessNames(_settings.Rules.Select(rule => rule.ProcessName));

        // 既にプロセスが起動している場合はステータスを設定
        if (_processMonitor.IsProcessRunning)
        {
            var runningProcessName = _processMonitor.GetRunningProcessNames().FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(runningProcessName))
            {
                ApplyPresenceForProcess(runningProcessName, "");
            }
        }
    }

    /// <summary>
    /// プロセス起動時のイベントハンドラ
    /// </summary>
    private void ProcessMonitor_ProcessStarted(object? sender, ProcessEventArgs e)
    {
        if (_discordManager == null)
        {
            return;
        }

        var rule = FindRuleByProcessName(e.ProcessName);
        if (rule == null)
        {
            return;
        }

        ApplyPresenceForProcess(e.ProcessName, e.WindowTitle);
    }

    /// <summary>
    /// プロセス終了時のイベントハンドラ
    /// </summary>
    private void ProcessMonitor_ProcessStopped(object? sender, ProcessEventArgs e)
    {
        if (_discordManager == null)
        {
            return;
        }

        var stillRunning = _processMonitor.GetRunningProcessNames();
        if (stillRunning.Count > 0)
        {
            ApplyPresenceForProcess(stillRunning[0], "");
            return;
        }

        _discordManager.ClearStatus();
        _presenceStartedAt = DateTime.MinValue;
    }

    private ProcessRule? FindRuleByProcessName(string processName)
    {
        return _settings.Rules.FirstOrDefault(rule =>
            string.Equals(rule.ProcessName, processName, StringComparison.OrdinalIgnoreCase));
    }

    private string ResolveDisplayName(ProcessRule rule, string windowTitle)
    {
        if (!string.IsNullOrWhiteSpace(rule.DisplayName))
        {
            return rule.DisplayName;
        }

        if (!string.IsNullOrWhiteSpace(windowTitle))
        {
            return windowTitle;
        }

        return rule.ProcessName;
    }

    private void ApplyPresenceForProcess(string processName, string windowTitle)
    {
        if (_discordManager == null)
        {
            return;
        }

        var rule = FindRuleByProcessName(processName);
        if (rule == null)
        {
            return;
        }

        var brandName = string.IsNullOrWhiteSpace(rule.BrandName) ? _settings.CompanyName : rule.BrandName;
        var stateText = string.IsNullOrWhiteSpace(brandName) ? "" : $"ブランド名：{brandName}";

        _presenceStartedAt = DateTime.Now;
        var payload = new PresencePayload
        {
            DisplayName = ResolveDisplayName(rule, windowTitle),
            StateText = stateText,
            LargeImageKey = rule.LargeImageKey,
            SmallImageKey = rule.SmallImageKey,
            Buttons = rule.Buttons
        };

        _discordManager.UpdatePresence(payload);
    }

    /// <summary>
    /// アプリケーションを終了
    /// </summary>
    private void ExitApplication()
    {
        _trayIcon.Visible = false;
        _hiddenForm?.Close();
        _processMonitor.Dispose();
        _discordManager?.Dispose();
        Application.Exit();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _trayIcon?.Dispose();
            _hiddenForm?.Dispose();
            _processMonitor?.Dispose();
            _discordManager?.Dispose();
        }
        base.Dispose(disposing);
    }
}
