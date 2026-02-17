# NovelGameDiscordRichPresence

ゲームやアプリの起動を自動検出してDiscord Rich Presenceに表示する常駐型アプリケーションです。

## 機能

- 複数プロセスの起動・終了を自動監視
- ゲーム実行中にDiscordプロフィールにステータス表示
- プロセスごとに表示名・画像キー・ボタン（最大2件）を設定可能
- タスクトレイに常駐
- 実行中プロセスまたはファイル選択でプロセスを簡単設定
- 設定の自動保存

## 必要な環境

### 1. .NET 10 SDK

.NET 10 SDKが必要です（.NET 6はサポート終了のため非推奨）

**インストール手順:**

1. [.NET 10 ダウンロードページ](https://dotnet.microsoft.com/ja-jp/download/dotnet/10.0)にアクセス
2. 「.NET 10.0 SDK」の最新版をダウンロード
3. インストーラーを実行
4. PowerShellで確認:

   ```powershell
   dotnet --version
   ```

   `10.0.x` のようなバージョン番号が表示されればOK

### 2. Discord Application ID

Discord Developer Portalでアプリケーションを作成し、Application IDを取得します。

**取得手順:**

1. [Discord Developer Portal](https://discord.com/developers/applications)にアクセス
2. 「New Application」ボタンをクリック
3. アプリケーション名を入力（例: "Sabbat of the Witch"）
4. 作成後、「General Information」タブの「Application ID」をコピー（18桁程度の数字）
5. （オプション）「Rich Presence」→「Art Assets」から画像をアップロード
   - 設定画面では、ここで登録した「画像キー（Key）」を指定します

## ビルドと実行

### コマンドラインでビルド

```powershell
# プロジェクトディレクトリに移動
cd "d:\H\サノバウィッチ\NovelGameDiscordRichPresence"

# NuGetパッケージを復元
dotnet restore

# ビルド
dotnet build

# 実行
dotnet run
```

### リリースビルド（最適化版）

```powershell
# リリースビルド
dotnet publish -c Release -r win-x64 --self-contained false

# 実行ファイルの場所
# bin\Release\net10.0-windows\win-x64\publish\NovelGameDiscordRichPresence.exe
```

### Visual Studioでビルド

1. `DiscordRichPresenceMonitor.csproj` をVisual Studio 2022で開く
2. F5キーでデバッグ実行、またはCtrl+Shift+Bでビルド

## 使い方

### 初回起動

1. アプリケーションを起動すると設定ダイアログが表示されます
2. 以下の情報を入力:
   - **Discord Application ID**: 先ほど取得した18桁の数字
   - **監視ルール（複数追加可能）**
     - **プロセス名**: 例 `SabbatOfTheWitch`
     - **表示名**: Discord に表示する名前（例: `サノバウィッチ`）
     - **Large Image Key / Small Image Key**: Discord Art Assets のキー
     - **ボタン1 / ボタン2**: ラベルとURL（`http` / `https`、最大2件）
3. 「保存」ボタンをクリック

### 通常使用

- アプリケーションはタスクトレイに常駐します
- 監視対象のゲーム/アプリを起動すると、自動的にDiscordステータスが更新されます
- タスクトレイアイコンを右クリックして **設定** から監視ルールを追加・編集・削除できます
- タスクトレイアイコンの **終了** でアプリケーションを終了できます

### 設定ファイルの場所

設定は自動保存されます:

```
%AppData%\NovelGameDiscordRichPresence\settings.json
```

## トラブルシューティング

### Discord RPCが動作しない

- Discordクライアントが起動していることを確認
- Discord Application IDが正しいか確認
- Discordを再起動してみる

### プロセスが検出されない

- プロセス名が正確か確認（拡張子.exeは不要）
- ゲームを管理者権限で実行している場合、このアプリも管理者権限で実行してみる
- タスクマネージャーで実際のプロセス名を確認

### 画像が表示されない

- 指定した `Large Image Key` / `Small Image Key` がDiscord Developer PortalのArt Assetsに存在するか確認
- 画像キーはURLではなく、Art Assetsのキー名を指定してください

### ボタンが表示されない

- ボタンURLが `http://` または `https://` で始まっているか確認
- Discord Rich Presenceの仕様上、ボタンは最大2件です

### ビルドエラー

- .NET 10 SDKがインストールされているか確認: `dotnet --version`
- NuGetパッケージを復元: `dotnet restore`

## サポートされているゲーム

任意のWindowsプロセスを監視できます。デフォルトでは「サノバウィッチ」（SabbatOfTheWitch.exe）向けに作成されていますが、設定で他のゲームにも対応できます。

## ライセンス

このプロジェクトはMITライセンスの下で公開されています。

## 使用ライブラリ

- [DiscordRichPresence](https://github.com/Lachee/discord-rpc-csharp) - Discord RPC C#実装
