# BTC Ticker JPY

<p align="center"><img src="packaging/Assets/logo-master-1024.png" width="120" alt="BTC Ticker JPY ロゴ"></p>

Windows・Android・Linux 向けの小さな常時手前表示ティッカーです。bitFlyer の **BTC/JPY 現物価格** をタスクバーのすぐ上にライブ表示し、設定した価格まで下落すると音でお知らせします。

![プラットフォーム](https://img.shields.io/badge/platform-Windows%20%7C%20Android%20%7C%20Linux-blue) ![言語](https://img.shields.io/badge/built%20with-C%23%20%2F%20.NET%208-purple)

**ウェブサイト: [arctichunterjp-ui.github.io/BTC-Ticker-JPY](https://arctichunterjp-ui.github.io/BTC-Ticker-JPY/)**

English: [README.md](README.md)

## ダウンロード

### ➡ Windows: [Microsoft Store で入手](https://apps.microsoft.com/detail/9NTM8F16ZR3G)（無料）— おすすめのインストール方法
### ➡ Android: [Google Play で入手](https://play.google.com/apps/testing/com.nihonjft.btctickerjpy) — クローズドテスト（先に[テスターグループ](https://groups.google.com/g/btc-ticker-jpy-testers)に参加）
### ➡ Linux: [最新版をダウンロード](https://github.com/arctichunterjp-ui/BTC-Ticker-JPY/releases/latest)

| お使いのコンピューター | ダウンロード | 手順 |
|---|---|---|
| **Windows 10/11**（Intel / Snapdragon） | **Microsoft Store** — [BTC Ticker JPY](https://apps.microsoft.com/detail/9NTM8F16ZR3G) | 「入手」をクリック — Microsoft の署名付きでインストールされ、サインイン時に自動で起動します |
| **Android** | **Google Play** — [クローズドテスト](https://play.google.com/apps/testing/com.nihonjft.btctickerjpy) | テスターグループ参加後、テスターになってインストール |
| **Linux x64**（一般的な PC） | `BTCTicker-vX.Y.Z-linux-x64.tar.gz` | 展開して `./run.sh` を実行 |
| **Linux ARM64** | `BTCTicker-vX.Y.Z-linux-arm64.tar.gz` | 展開して `./run.sh` を実行 |

.NET のインストールは不要です。必要なものはすべて含まれています。

> **Windows の方へ:** Store 版は Microsoft の署名付きで、ブロックされることはありません。こちらがおすすめです。上級者向けに [Releases ページ](https://github.com/arctichunterjp-ui/BTC-Ticker-JPY/releases) に zip 版もありますが、署名されていないため Windows Smart App Control にブロックされる場合があります。

## できること

- [bitFlyer 公開 API](https://api.bitflyer.com/v1/ticker?product_code=BTC_JPY) から BTC/JPY の最新価格を 15 秒ごとに表示
- 上昇すると **緑**、下落すると **赤** に価格の色が変わります
- タスクバーの上（初期位置は右下）に表示。ドラッグで好きな場所へ移動できます
- **価格アラート**: 右クリック →「アラート価格の設定」。設定価格まで下落すると「アラート価格に到達」の表示と音（3 回）でお知らせします。アラート価格は次回起動時にも保存されます（Install.bat 版アプリとスクリプトは設定ファイルを共有します。Microsoft Store 版は独立しています —「設定」参照）
- **日本語 UI**: インターフェース全体を日本語／英語で表示できます。右クリック →「表示 → 言語」（自動は Windows の言語に従います）
- **トレイアイコン**: ツールチップに現在価格を表示。ダブルクリックでティッカーの表示／非表示、アラート時には通知も表示します
- **表示オプション**: ダーク／ライトテーマ、コンパクト／大サイズ、不透明度、常に手前に表示の切り替え。右クリック →「表示」から変更できます
- **マスコット「Bit」**: ウィンドウとトレイアイコンに表示される小さなコインのキャラクターが、価格に反応します（上昇で喜び、下落で心配、動きがないと眠そう、アラート到達で大慌て）。右クリック →「表示」→「マスコット（Bit）」でオフにできます
- アカウント不要、API キー不要、データ収集なし。15 秒に 1 回、読み取り専用の HTTPS リクエストだけです。[プライバシーポリシー](https://sites.google.com/view/btcticker-privacy)をご覧ください

## スクリーンショット

タスクバーの上のティッカー:

![デスクトップ上の BTC Ticker JPY](docs/screenshot-desktop.jpg)

アラート価格に到達したとき:

![アラート状態の BTC Ticker JPY](docs/screenshot-alert.jpg)

Linux 版（日本語、アラート状態）:

![Linux 版 BTC Ticker JPY - 日本語アラート状態](docs/screenshot-linux-ja-alert.jpg)

Linux 版（英語、ライトテーマ、大サイズ）:

![Linux 版 BTC Ticker JPY - 英語ライトテーマ](docs/screenshot-linux-en-light.jpg)

## バージョンについて

| バージョン | フォルダ | 動作環境 |
|---|---|---|
| **Windows アプリ**（Windows では推奨） | `app/` | Windows 10/11（ARM64 / x64） |
| **Android アプリ** | `android/` | Android（Google Play クローズドテスト） |
| **Linux アプリ** | `linux/` | 最新の Linux デスクトップ（x64 / ARM64） |
| **PowerShell スクリプト** | `script/` | Windows PowerShell 5.1 以降 |

Windows 版と Linux 版は、アラート判定・設定ファイル・UI 文字列・ログを共有しています。違うのはウィンドウ部分だけです（Windows は WinForms、Linux は Avalonia）。

### Windows アプリ

簡単なのは Microsoft Store を使う方法です（上記の「ダウンロード」参照）。Microsoft 署名付きで、サインイン時に自動起動します。（Releases の zip + Install.bat も引き続き使えます。）

自分でビルドする場合（.NET 8 SDK が必要）:

```powershell
cd app
dotnet publish -c Release -r win-arm64 --self-contained true   # または win-x64
```

自作ビルドのインストールには `Install.bat`（`%LOCALAPPDATA%\BTCTicker` へコピーし、スタートメニューとスタートアップのショートカットを作成）、削除には `Uninstall.bat` を使います。

### Linux アプリ

簡単なのは上記の tarball を使う方法です。自分でビルドする場合（.NET 8 SDK が必要）:

```bash
cd linux
dotnet publish -c Release -r linux-x64 --self-contained true   # または linux-arm64
```

設定は `~/.local/share/BTCTicker` に保存されます（`settings.txt`、`ui.txt`、`error.log`）。アラート音は `paplay` / `aplay` がある場合に再生されます。トレイアイコンの対応はデスクトップ環境によります。

### PowerShell スクリプト

```powershell
cd script
.\Start-BTC-Ticker.bat
```

ティッカーを右クリックすると、アラート価格の設定や終了ができます。

## 設定

アラート価格は `%LOCALAPPDATA%\BTCTicker\settings.txt` に保存され、スクリプト版と Install.bat 版アプリで共有されます。初期値は ¥9,200,000 です。

Microsoft Store（MSIX）版は、Windows の仕様により設定をアプリ専用フォルダに保存します。そのため Store 版はスクリプト版とアラート価格を共有しません。お使いのバージョン側で一度設定してください。

表示設定（言語、テーマ、サイズ、不透明度、常に手前に表示）は同じフォルダの `ui.txt` に保存されます。問題が起きたときは同じフォルダの `error.log` に記録されます。右クリック →「ログフォルダーを開く」から確認できます。

## トラブルシューティング

ティッカーの更新が止まったり動作がおかしいときは、右クリック →「ログフォルダーを開く」で `error.log` を確認してください。不具合報告の際に添えていただけると助かります。

## 開発

アラート判定の単体テストを実行できます（OS 不問、.NET 8 SDK が必要）:

```
dotnet test tests/BTCTicker.Tests/BTCTicker.Tests.csproj
```

## ライセンス

MIT — `LICENSE` をご覧ください。

---

[NihonJFT](https://www.youtube.com/@NihonJFT) が作りました。
