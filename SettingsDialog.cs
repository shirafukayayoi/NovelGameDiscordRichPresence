using System.Diagnostics;

namespace DiscordRichPresenceMonitor;

/// <summary>
/// 設定ダイアログ
/// </summary>
public partial class SettingsDialog : Form
{
    private TextBox appIdTextBox = null!;
    private ListBox rulesListBox = null!;
    private ComboBox processComboBox = null!;
    private TextBox displayNameTextBox = null!;
    private TextBox brandNameTextBox = null!;
    private TextBox largeImageKeyTextBox = null!;
    private TextBox smallImageKeyTextBox = null!;
    private TextBox button1LabelTextBox = null!;
    private TextBox button1UrlTextBox = null!;
    private TextBox button2LabelTextBox = null!;
    private TextBox button2UrlTextBox = null!;

    private Button refreshButton = null!;
    private Button browseButton = null!;
    private Button addRuleButton = null!;
    private Button removeRuleButton = null!;
    private Button saveButton = null!;
    private Button cancelButton = null!;

    private readonly List<ProcessRule> _rules = new();
    private bool _isLoadingRule = false;

    public AppSettings Settings { get; private set; }

    public SettingsDialog(AppSettings settings)
    {
        Settings = new AppSettings
        {
            DiscordApplicationId = settings.DiscordApplicationId,
            ProcessName = settings.ProcessName,
            GameTitle = settings.GameTitle,
            Rules = settings.Rules
                .Select(CloneRule)
                .ToList()
        }.Normalize();

        _rules.AddRange(Settings.Rules.Select(CloneRule));
        if (_rules.Count == 0)
        {
            _rules.Add(new ProcessRule());
        }

        InitializeComponent();
        LoadProcessList();
        LoadRulesToList();
    }

    private static ProcessRule CloneRule(ProcessRule source)
    {
        return new ProcessRule
        {
            ProcessName = source.ProcessName,
            DisplayName = source.DisplayName,
            BrandName = source.BrandName,
            LargeImageKey = source.LargeImageKey,
            SmallImageKey = source.SmallImageKey,
            Buttons = source.Buttons
                .Select(button => new PresenceButtonSetting
                {
                    Label = button.Label,
                    Url = button.Url
                })
                .ToList()
        };
    }

    private void InitializeComponent()
    {
        this.Text = "NovelGameDiscordRichPresence 設定";
        this.Size = new Size(980, 640);
        this.MinimumSize = new Size(900, 580);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.AutoScaleMode = AutoScaleMode.Dpi;

        var mainPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(10)
        };
        mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var appIdPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };

        appIdPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        appIdPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        appIdPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var appIdLabel = new Label
        {
            Text = "Discord Application ID:",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 7, 8, 0)
        };
        appIdTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Text = Settings.DiscordApplicationId,
            PlaceholderText = "Discord Developer PortalのApplication ID"
        };

        appIdPanel.Controls.Add(appIdLabel, 0, 0);
        appIdPanel.Controls.Add(appIdTextBox, 1, 0);

        var splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1
        };
        splitContainer.Panel1MinSize = 180;

        rulesListBox = new ListBox
        {
            Dock = DockStyle.Fill
        };
        rulesListBox.SelectedIndexChanged += RulesListBox_SelectedIndexChanged;

        addRuleButton = new Button { Text = "追加", Width = 80 };
        addRuleButton.Click += AddRuleButton_Click;
        removeRuleButton = new Button { Text = "削除", Width = 80 };
        removeRuleButton.Click += RemoveRuleButton_Click;

        var leftButtonsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 6, 0, 0)
        };
        leftButtonsPanel.Controls.Add(removeRuleButton);
        leftButtonsPanel.Controls.Add(addRuleButton);

        splitContainer.Panel1.Controls.Add(rulesListBox);
        splitContainer.Panel1.Controls.Add(leftButtonsPanel);

        var editorLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 3,
            RowCount = 9,
            Padding = new Padding(0, 0, 0, 0),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        editorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        editorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        editorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));

        var processLabel = new Label { Text = "プロセス名:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        processComboBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
        processComboBox.TextChanged += RuleFieldChanged;

        refreshButton = new Button { Text = "更新", Dock = DockStyle.Fill };
        refreshButton.Click += (s, e) => LoadProcessList();

        var fileLabel = new Label { Text = "実行ファイル:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        browseButton = new Button { Text = "ファイル選択", Dock = DockStyle.Fill };
        browseButton.Click += BrowseButton_Click;

        var displayNameLabel = new Label { Text = "表示名:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        displayNameTextBox = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Discordに表示する名前" };
        displayNameTextBox.TextChanged += RuleFieldChanged;

        var brandNameLabel = new Label { Text = "ブランド (State):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        brandNameTextBox = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Discordに表示するブランド名" };
        brandNameTextBox.TextChanged += RuleFieldChanged;

        var largeImageLabel = new Label { Text = "Large Image Key:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        largeImageKeyTextBox = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "例: game_icon" };
        largeImageKeyTextBox.TextChanged += RuleFieldChanged;

        var smallImageLabel = new Label { Text = "Small Image Key:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        smallImageKeyTextBox = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "任意" };
        smallImageKeyTextBox.TextChanged += RuleFieldChanged;

        var button1Label = new Label { Text = "ボタン1 (Label/URL):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        var button1Panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        button1Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        button1Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        button1Panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        button1LabelTextBox = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "例: 公式サイト" };
        button1UrlTextBox = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "https://..." };
        button1LabelTextBox.TextChanged += RuleFieldChanged;
        button1UrlTextBox.TextChanged += RuleFieldChanged;
        button1Panel.Controls.Add(button1LabelTextBox, 0, 0);
        button1Panel.Controls.Add(button1UrlTextBox, 1, 0);

        var button2Label = new Label { Text = "ボタン2 (Label/URL):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        var button2Panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        button2Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        button2Panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        button2Panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        button2LabelTextBox = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "例: Wiki" };
        button2UrlTextBox = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "https://..." };
        button2LabelTextBox.TextChanged += RuleFieldChanged;
        button2UrlTextBox.TextChanged += RuleFieldChanged;
        button2Panel.Controls.Add(button2LabelTextBox, 0, 0);
        button2Panel.Controls.Add(button2UrlTextBox, 1, 0);

        editorLayout.Controls.Add(processLabel, 0, 0);
        editorLayout.Controls.Add(processComboBox, 1, 0);
        editorLayout.Controls.Add(refreshButton, 2, 0);

        editorLayout.Controls.Add(fileLabel, 0, 1);
        editorLayout.Controls.Add(browseButton, 1, 1);
        editorLayout.SetColumnSpan(browseButton, 2);

        editorLayout.Controls.Add(displayNameLabel, 0, 2);
        editorLayout.Controls.Add(displayNameTextBox, 1, 2);
        editorLayout.SetColumnSpan(displayNameTextBox, 2);

        editorLayout.Controls.Add(brandNameLabel, 0, 3);
        editorLayout.Controls.Add(brandNameTextBox, 1, 3);
        editorLayout.SetColumnSpan(brandNameTextBox, 2);

        editorLayout.Controls.Add(largeImageLabel, 0, 4);
        editorLayout.Controls.Add(largeImageKeyTextBox, 1, 4);
        editorLayout.SetColumnSpan(largeImageKeyTextBox, 2);

        editorLayout.Controls.Add(smallImageLabel, 0, 5);
        editorLayout.Controls.Add(smallImageKeyTextBox, 1, 5);
        editorLayout.SetColumnSpan(smallImageKeyTextBox, 2);

        editorLayout.Controls.Add(button1Label, 0, 6);
        editorLayout.Controls.Add(button1Panel, 1, 6);
        editorLayout.SetColumnSpan(button1Panel, 2);

        editorLayout.Controls.Add(button2Label, 0, 7);
        editorLayout.Controls.Add(button2Panel, 1, 7);
        editorLayout.SetColumnSpan(button2Panel, 2);

        var noteLabel = new Label
        {
            Text = "※ 画像はDiscord Developer PortalのArt Assetsキーを指定します。ボタンは最大2件。",
            ForeColor = SystemColors.GrayText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        editorLayout.Controls.Add(noteLabel, 0, 8);
        editorLayout.SetColumnSpan(noteLabel, 3);

        var editorContainer = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(0, 0, 8, 0)
        };
        editorContainer.Controls.Add(editorLayout);
        splitContainer.Panel2.Controls.Add(editorContainer);

        saveButton = new Button { Text = "保存", Width = 100 };
        saveButton.Click += SaveButton_Click;
        cancelButton = new Button { Text = "キャンセル", Width = 100 };
        cancelButton.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };
        buttonPanel.Controls.Add(cancelButton);
        buttonPanel.Controls.Add(saveButton);

        mainPanel.Controls.Add(appIdPanel, 0, 0);
        mainPanel.Controls.Add(splitContainer, 0, 1);
        mainPanel.Controls.Add(buttonPanel, 0, 2);

        this.Controls.Add(mainPanel);

        this.Shown += (s, e) =>
        {
            var minimum = splitContainer.Panel1MinSize;
            var maximum = splitContainer.Width - splitContainer.Panel2MinSize;
            if (maximum <= minimum)
            {
                return;
            }

            var desired = Math.Min(280, maximum);
            if (desired < minimum)
            {
                desired = minimum;
            }

            splitContainer.SplitterDistance = desired;
        };
    }

    /// <summary>
    /// 実行中のプロセスをリストに読み込む
    /// </summary>
    private void LoadProcessList()
    {
        var currentText = processComboBox.Text;
        processComboBox.Items.Clear();

        try
        {
            var processes = Process.GetProcesses()
                .Where(p => !string.IsNullOrWhiteSpace(p.ProcessName))
                .OrderBy(p => p.ProcessName)
                .Select(p => p.ProcessName)
                .Distinct()
                .ToList();

            foreach (var processName in processes)
            {
                processComboBox.Items.Add(processName);
            }

            if (!string.IsNullOrWhiteSpace(currentText))
            {
                processComboBox.Text = currentText;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"プロセスリストの取得に失敗しました: {ex.Message}", 
                "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// ファイル選択ボタンのクリック
    /// </summary>
    private void BrowseButton_Click(object? sender, EventArgs e)
    {
        using var openFileDialog = new OpenFileDialog
        {
            Filter = "実行ファイル (*.exe)|*.exe|すべてのファイル (*.*)|*.*",
            Title = "監視するゲームの実行ファイルを選択"
        };

        if (openFileDialog.ShowDialog() == DialogResult.OK)
        {
            var fileName = Path.GetFileNameWithoutExtension(openFileDialog.FileName);
            processComboBox.Text = fileName;

            if (string.IsNullOrWhiteSpace(displayNameTextBox.Text))
            {
                displayNameTextBox.Text = fileName;
            }
        }
    }

    private void LoadRulesToList()
    {
        _isLoadingRule = true;
        rulesListBox.Items.Clear();

        foreach (var rule in _rules)
        {
            rulesListBox.Items.Add(GetRuleDisplay(rule));
        }

        if (rulesListBox.Items.Count > 0)
        {
            rulesListBox.SelectedIndex = Math.Min(rulesListBox.Items.Count - 1, 0);
        }

        _isLoadingRule = false;
        LoadSelectedRuleToEditor();
    }

    private static string GetRuleDisplay(ProcessRule rule)
    {
        var processName = string.IsNullOrWhiteSpace(rule.ProcessName) ? "(未設定)" : rule.ProcessName;
        var displayName = string.IsNullOrWhiteSpace(rule.DisplayName) ? processName : rule.DisplayName;
        return $"{displayName} [{processName}]";
    }

    private void RulesListBox_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_isLoadingRule)
        {
            return;
        }

        LoadSelectedRuleToEditor();
    }

    private void LoadSelectedRuleToEditor()
    {
        var rule = GetSelectedRule();
        if (rule == null)
        {
            return;
        }

        _isLoadingRule = true;
        processComboBox.Text = rule.ProcessName;
        displayNameTextBox.Text = rule.DisplayName;
        brandNameTextBox.Text = rule.BrandName;
        largeImageKeyTextBox.Text = rule.LargeImageKey;
        smallImageKeyTextBox.Text = rule.SmallImageKey;

        var button1 = rule.Buttons.ElementAtOrDefault(0);
        var button2 = rule.Buttons.ElementAtOrDefault(1);

        button1LabelTextBox.Text = button1?.Label ?? "";
        button1UrlTextBox.Text = button1?.Url ?? "";
        button2LabelTextBox.Text = button2?.Label ?? "";
        button2UrlTextBox.Text = button2?.Url ?? "";
        _isLoadingRule = false;
    }

    private ProcessRule? GetSelectedRule()
    {
        if (_rules.Count == 0)
        {
            return null;
        }

        if (rulesListBox.SelectedIndex < 0 || rulesListBox.SelectedIndex >= _rules.Count)
        {
            return _rules[0];
        }

        return _rules[rulesListBox.SelectedIndex];
    }

    private void AddRuleButton_Click(object? sender, EventArgs e)
    {
        ApplyEditorToSelectedRule();

        var processName = processComboBox.Text.Trim();
        var newRule = new ProcessRule
        {
            ProcessName = processName,
            DisplayName = processName
        };

        _rules.Add(newRule);
        rulesListBox.Items.Add(GetRuleDisplay(newRule));
        rulesListBox.SelectedIndex = rulesListBox.Items.Count - 1;
    }

    private void RemoveRuleButton_Click(object? sender, EventArgs e)
    {
        if (rulesListBox.SelectedIndex < 0)
        {
            return;
        }

        var index = rulesListBox.SelectedIndex;
        _rules.RemoveAt(index);
        rulesListBox.Items.RemoveAt(index);

        if (rulesListBox.Items.Count > 0)
        {
            rulesListBox.SelectedIndex = Math.Min(index, rulesListBox.Items.Count - 1);
            return;
        }

        _rules.Add(new ProcessRule());
        rulesListBox.Items.Add(GetRuleDisplay(_rules[0]));
        rulesListBox.SelectedIndex = 0;
    }

    private void RuleFieldChanged(object? sender, EventArgs e)
    {
        if (_isLoadingRule)
        {
            return;
        }

        ApplyEditorToSelectedRule();
    }

    private void ApplyEditorToSelectedRule()
    {
        var selectedIndex = rulesListBox.SelectedIndex;
        if (selectedIndex < 0 && _rules.Count > 0)
        {
            selectedIndex = 0;
        }

        if (selectedIndex < 0 || selectedIndex >= _rules.Count)
        {
            return;
        }

        var rule = _rules[selectedIndex];
        if (rule == null)
        {
            return;
        }

        rule.ProcessName = processComboBox.Text.Trim();
        rule.DisplayName = displayNameTextBox.Text.Trim();
        rule.BrandName = brandNameTextBox.Text.Trim();
        rule.LargeImageKey = largeImageKeyTextBox.Text.Trim();
        rule.SmallImageKey = smallImageKeyTextBox.Text.Trim();

        var buttons = new List<PresenceButtonSetting>();
        AddButtonIfAny(buttons, button1LabelTextBox.Text, button1UrlTextBox.Text);
        AddButtonIfAny(buttons, button2LabelTextBox.Text, button2UrlTextBox.Text);
        rule.Buttons = buttons;

        if (selectedIndex >= 0)
        {
            _isLoadingRule = true;
            rulesListBox.Items[selectedIndex] = GetRuleDisplay(rule);
            _isLoadingRule = false;
        }
    }

    private static void AddButtonIfAny(List<PresenceButtonSetting> buttons, string label, string url)
    {
        var trimmedLabel = label.Trim();
        var trimmedUrl = url.Trim();

        if (string.IsNullOrWhiteSpace(trimmedLabel) && string.IsNullOrWhiteSpace(trimmedUrl))
        {
            return;
        }

        if (!TryNormalizeButtonUrl(trimmedUrl, out var normalizedUrl))
        {
            normalizedUrl = trimmedUrl;
        }

        buttons.Add(new PresenceButtonSetting
        {
            Label = trimmedLabel,
            Url = normalizedUrl
        });
    }

    private static bool TryNormalizeButtonUrl(string url, out string normalized)
    {
        normalized = url.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return false;
        }

        if (!normalized.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !normalized.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            normalized = $"https://{normalized}";
        }

        return Uri.TryCreate(normalized, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    /// <summary>
    /// 保存ボタンのクリック
    /// </summary>
    private void SaveButton_Click(object? sender, EventArgs e)
    {
        if (IsIncompleteButtonInput(button1LabelTextBox.Text, button1UrlTextBox.Text) ||
            IsIncompleteButtonInput(button2LabelTextBox.Text, button2UrlTextBox.Text))
        {
            MessageBox.Show("ボタンは『ラベルとURL』をセットで入力してください。",
                "入力エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        ApplyEditorToSelectedRule();

        if (string.IsNullOrWhiteSpace(appIdTextBox.Text))
        {
            MessageBox.Show("Discord Application IDを入力してください。",
                "入力エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var normalizedRules = _rules
            .Select(CloneRule)
            .Select(rule => rule.Normalize())
            .Where(rule => rule.IsValid())
            .ToList();

        if (normalizedRules.Count == 0)
        {
            MessageBox.Show("監視するプロセスを1件以上設定してください。", 
                "入力エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        foreach (var rule in normalizedRules)
        {
            if (rule.Buttons.Any(button => !button.IsValid()))
            {
                MessageBox.Show("ボタンURLが無効です。http:// または https:// のURLを入力してください。\n（例: https://example.com）",
                    "入力エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }

        Settings = new AppSettings
        {
            DiscordApplicationId = appIdTextBox.Text.Trim(),
            Rules = normalizedRules
        }.Normalize();

        this.DialogResult = DialogResult.OK;
        this.Close();
    }

    private static bool IsIncompleteButtonInput(string label, string url)
    {
        var hasLabel = !string.IsNullOrWhiteSpace(label);
        var hasUrl = !string.IsNullOrWhiteSpace(url);
        return hasLabel != hasUrl;
    }
}
