using DiscordRPC;
using DiscordRPC.Logging;

namespace DiscordRichPresenceMonitor;

public class PresencePayload
{
    public string DisplayName { get; set; } = "";

    public string StateText { get; set; } = "";

    public string LargeImageKey { get; set; } = "";

    public string SmallImageKey { get; set; } = "";

    public List<PresenceButtonSetting> Buttons { get; set; } = new();
}

/// <summary>
/// Discord Rich Presenceを管理するクラス
/// </summary>
public class DiscordManager : IDisposable
{
    private DiscordRpcClient? _client;
    private readonly System.Threading.Timer _invokeTimer;

    public DiscordManager()
    {
        // 100ms間隔でInvokeを呼び出す
        _invokeTimer = new System.Threading.Timer(InvokeCallback, null, 
            TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(100));
    }

    public event EventHandler<string>? OnStatusMessage;

    /// <summary>
    /// Discord RPCクライアントを初期化
    /// </summary>
    public bool Initialize(string applicationId)
    {
        try
        {
            // 既存のクライアントがあれば破棄
            _client?.Dispose();

            OnStatusMessage?.Invoke(this, $"Discord RPC初期化中... (App ID: {applicationId})");

            _client = new DiscordRpcClient(applicationId);
            _client.Logger = new ConsoleLogger() { Level = LogLevel.Info };

            // イベントハンドラの設定
            _client.OnReady += (sender, e) =>
            {
                OnStatusMessage?.Invoke(this, $"Discord RPCに接続しました: {e.User.Username}");
            };

            _client.OnError += (sender, e) =>
            {
                OnStatusMessage?.Invoke(this, $"Discord RPCエラー: {e.Message}");
            };

            _client.OnConnectionFailed += (sender, e) =>
            {
                OnStatusMessage?.Invoke(this, $"Discord接続失敗: {e.FailedPipe}");
            };

            _client.Initialize();
            OnStatusMessage?.Invoke(this, "Discord RPCクライアントを初期化しました");
            return true;
        }
        catch (Exception ex)
        {
            var errorMessage = $"Discord RPCの初期化に失敗しました。\n\n" +
                             $"エラー: {ex.Message}\n\n" +
                             $"確認事項:\n" +
                             $"1. Discordクライアントが起動していますか？\n" +
                             $"2. Application ID: {applicationId}\n" +
                             $"3. Discord設定→アクティビティステータス→\n" +
                             $"   「アクティビティを表示」がONになっていますか？";
            
            MessageBox.Show(errorMessage, "Discord RPC エラー",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    /// <summary>
    /// Presenceを設定
    /// </summary>
    public void UpdatePresence(PresencePayload payload)
    {
        if (_client == null || !_client.IsInitialized)
        {
            OnStatusMessage?.Invoke(this, "Discord RPCが初期化されていません");
            return;
        }

        try
        {
            var validButtons = payload.Buttons
                .Where(button => button.IsValid())
                .Take(2)
                .Select(button => new DiscordRPC.Button
                {
                    Label = button.Label,
                    Url = button.Url
                })
                .ToArray();

            var presence = new RichPresence
            {
                Details = string.IsNullOrWhiteSpace(payload.DisplayName) ? "起動中" : payload.DisplayName,
                State = string.IsNullOrWhiteSpace(payload.StateText) ? null : payload.StateText,
                Timestamps = Timestamps.Now,
                Assets = new Assets
                {
                    LargeImageKey = string.IsNullOrWhiteSpace(payload.LargeImageKey) ? null : payload.LargeImageKey,
                    LargeImageText = string.IsNullOrWhiteSpace(payload.DisplayName) ? null : payload.DisplayName,
                    SmallImageKey = string.IsNullOrWhiteSpace(payload.SmallImageKey) ? null : payload.SmallImageKey,
                    SmallImageText = string.IsNullOrWhiteSpace(payload.DisplayName) ? null : payload.DisplayName
                }
            };

            if (validButtons.Length > 0)
            {
                presence.Buttons = validButtons;
            }

            _client.SetPresence(presence);
            OnStatusMessage?.Invoke(this, $"Presenceを設定: {presence.Details}");
        }
        catch (Exception ex)
        {
            OnStatusMessage?.Invoke(this, $"SetPresence Error: {ex.Message}");
        }
    }

    /// <summary>
    /// ステータスをクリア
    /// </summary>
    public void ClearStatus()
    {
        if (_client == null || !_client.IsInitialized)
        {
            return;
        }

        try
        {
            _client.ClearPresence();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ClearPresence Error: {ex.Message}");
        }
    }

    /// <summary>
    /// 定期的にInvokeを呼び出す
    /// </summary>
    private void InvokeCallback(object? state)
    {
        try
        {
            _client?.Invoke();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Invoke Error: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _invokeTimer?.Dispose();
        _client?.Dispose();
    }
}
