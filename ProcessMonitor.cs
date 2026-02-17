using System.Diagnostics;

namespace DiscordRichPresenceMonitor;

/// <summary>
/// プロセス起動イベントの引数
/// </summary>
public class ProcessEventArgs : EventArgs
{
    public string ProcessName { get; set; } = "";
    public string WindowTitle { get; set; } = "";
}

/// <summary>
/// プロセスの起動・終了を監視するクラス
/// </summary>
public class ProcessMonitor : IDisposable
{
    private readonly System.Threading.Timer _timer;
    private readonly object _syncRoot = new();
    private HashSet<string> _processNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, bool> _runningStates = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _lastWindowTitles = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// プロセスが起動したときに発生するイベント
    /// </summary>
    public event EventHandler<ProcessEventArgs>? ProcessStarted;

    /// <summary>
    /// プロセスが終了したときに発生するイベント
    /// </summary>
    public event EventHandler<ProcessEventArgs>? ProcessStopped;

    public ProcessMonitor()
    {
        // 5秒間隔でプロセスをチェック
        _timer = new System.Threading.Timer(CheckProcess, null, TimeSpan.Zero, TimeSpan.FromSeconds(5));
    }

    /// <summary>
    /// 監視するプロセス名一覧（拡張子なし）
    /// </summary>
    public void SetProcessNames(IEnumerable<string> processNames)
    {
        lock (_syncRoot)
        {
            _processNames = processNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var removedKeys = _runningStates.Keys
                .Where(existing => !_processNames.Contains(existing))
                .ToList();

            foreach (var removed in removedKeys)
            {
                _runningStates.Remove(removed);
                _lastWindowTitles.Remove(removed);
            }

            foreach (var name in _processNames)
            {
                if (!_runningStates.ContainsKey(name))
                {
                    _runningStates[name] = false;
                }

                if (!_lastWindowTitles.ContainsKey(name))
                {
                    _lastWindowTitles[name] = "";
                }
            }
        }
    }

    /// <summary>
    /// プロセスの存在をチェック
    /// </summary>
    private void CheckProcess(object? state)
    {
        string[] processNames;

        lock (_syncRoot)
        {
            processNames = _processNames.ToArray();
        }

        if (processNames.Length == 0)
        {
            return;
        }

        try
        {
            foreach (var processName in processNames)
            {
                var processes = Process.GetProcessesByName(processName);
                var isRunning = processes.Length > 0;
                string windowTitle = "";
                bool wasRunning;

                lock (_syncRoot)
                {
                    wasRunning = _runningStates.TryGetValue(processName, out var running) && running;
                }

                // ウィンドウタイトルを取得
                if (isRunning)
                {
                    try
                    {
                        var process = processes[0];
                        if (process.MainWindowHandle != IntPtr.Zero)
                        {
                            windowTitle = process.MainWindowTitle;
                        }
                    }
                    catch
                    {
                    }
                }

                foreach (var process in processes)
                {
                    process.Dispose();
                }

                if (isRunning && !wasRunning)
                {
                    lock (_syncRoot)
                    {
                        _runningStates[processName] = true;
                        _lastWindowTitles[processName] = windowTitle;
                    }

                    ProcessStarted?.Invoke(this, new ProcessEventArgs
                    {
                        ProcessName = processName,
                        WindowTitle = windowTitle
                    });
                }
                else if (!isRunning && wasRunning)
                {
                    lock (_syncRoot)
                    {
                        _runningStates[processName] = false;
                        _lastWindowTitles[processName] = "";
                    }

                    ProcessStopped?.Invoke(this, new ProcessEventArgs
                    {
                        ProcessName = processName,
                        WindowTitle = ""
                    });
                }
            }
        }
        catch (Exception ex)
        {
            // プロセスアクセスエラーは無視
            Debug.WriteLine($"Process check error: {ex.Message}");
        }
    }

    /// <summary>
    /// 現在いずれかの監視プロセスが実行中かどうか
    /// </summary>
    public bool IsProcessRunning
    {
        get
        {
            lock (_syncRoot)
            {
                return _runningStates.Values.Any(v => v);
            }
        }
    }

    /// <summary>
    /// 現在起動中の監視プロセス名一覧
    /// </summary>
    public List<string> GetRunningProcessNames()
    {
        lock (_syncRoot)
        {
            return _runningStates
                .Where(kvp => kvp.Value)
                .Select(kvp => kvp.Key)
                .ToList();
        }
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
