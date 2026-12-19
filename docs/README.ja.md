<div align="center">

# DS Hub

**Windows 用 PlayStation DualShock 4 & DualSense コントローラーマネージャー**

[![公式サイト](https://img.shields.io/badge/Website-dshub.orhanunal.com.tr-4F8CFF?style=flat-square)](https://dshub.orhanunal.com.tr/)
[![リリース](https://img.shields.io/github/v/release/motorhan/ds-hub?style=flat-square&color=4F8CFF)](https://github.com/motorhan/ds-hub/releases/latest)
[![プラットフォーム](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6?style=flat-square)](https://github.com/motorhan/ds-hub/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?style=flat-square)](https://dotnet.microsoft.com/)
[![ライセンス](https://img.shields.io/badge/License-GPL--3.0-blue?style=flat-square)](../LICENSE)

🌐 [**公式サイト**](https://dshub.orhanunal.com.tr/) · [English](../README.md) · [Türkçe](README.tr.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **日本語**

</div>

---

## 概要

**DS Hub** は、**PlayStation DualShock 4 (v1 / v2)** と **DualSense / DualSense Edge (PS5)** コントローラーを USB / Bluetooth で管理する、軽量でモダンな Windows デスクトップアプリです。単一の実行ファイルで **最大 4 台の同時接続** に対応します。

## 主な機能

- **内蔵オフラインコントローラードライバー** — **ViGEmBus v1.22.0** は `DSHub.exe` に内蔵され、初回起動時に UAC 確認 1 回でオフラインインストールされます。スキップした場合は次回起動時に再度確認されます（*設定* からいつでもインストール可能）。
- **ハードウェア対応 UI** — USB / Bluetooth 接続の **DualShock 4 v1**、**DualShock 4 v2**、**DualSense**、**DualSense Edge** を判別し、そのハードウェアと接続方式で使えるタブと設定だけを表示します。
- **動的マルチコントローラーバー（4 スロット）** — 接続中のコントローラーをスロット番号・モデル・接続方式・バッテリー残量・充電状態・ライトバーの色とともに表示します。
- **仮想コントローラー** — ViGEmBus による **Xbox 360 (XInput)** / **DualShock 4** 仮想出力の切り替え。
- **DualSense (PS5) 設定** — L2/R2 個別の強さで動作するリアルタイム **アダプティブトリガー**（`オフ`、`抵抗`、`ウェポン`、`振動`、`弓`）、プレイヤー LED の数と明るさ、ミュート LED モード、精密/クラシックのハプティクス。*（DualSense / Edge 接続時に DualSense タブが自動表示されます。）*
- **ライトバー & 5 段階バッテリーモード** — HSV カラーピッカー、最近使った色、明るさ、LED オフ、**20% 刻みの自動バッテリーカラー**（`81–100%`、`61–80%`、`41–60%`、`21–40%`、`0–20%` と充電中カラー）。
- **タッチパッドマウス** — 1 本指タップ = 左クリック（ダブルクリック対応）、2 本指タップ = 右クリック、感度調整可能。
- **オーディオ & マイク**
  - **DS4 v2** と **DualSense / Edge** のネイティブ USB オーディオ（DualSense 内蔵マイク、3.5mm AUX マイク、エコー/ノイズキャンセル対応）。DualSense の音声とマイクは **USB 接続時のみ** 動作します（Windows の Bluetooth では転送されません）。DS4 v1 には USB オーディオがありません。
  - 無料の **VB-CABLE** 仮想オーディオドライバーによる、コントローラーの 3.5mm ジャックへの **DS4 Bluetooth ワイヤレス音声**（下記参照）。DS4 の Bluetooth **マイクは Windows の Bluetooth HID では非対応** です — マイクを使うには USB で接続してください。
  - *PC の音声に戻す*、*Windows のサウンド設定*、オーディオ自動化スイッチは、コントローラーの音声がない場合でも常に使用できます。
- **プロファイル & ライブテスト** — 5 つの内蔵プロファイル（**デフォルト**、**FPS**、**レース**、**ストーリー (PS)**、**バッテリー節約**）と独自のカスタムプロファイル（*Enter* で保存）、左右個別のデッドゾーン、モデル対応のスティック/トリガー/ボタン & 振動ライブテスター。
- **5 言語対応** — **English**、**Türkçe**、**Deutsch**、**Español**、**日本語**。初回起動時は Windows の表示言語が自動選択され、*設定* やインストーラーでいつでも変更できます。
- **検証付き自動アップデート** — 起動時に GitHub Releases を確認し、ワンクリックでアプリ内アップデートできます。ダウンロードしたファイルは適用前にリリースの **SHA-256** で検証され、更新後のアプリは通常ユーザー（非管理者）として再起動し、一時ファイルは削除されます。
- **堅牢 & アクセシブル** — バックアップ付きのアトミックな設定保存、`%LOCALAPPDATA%\DS Hub\crash.log` へのクラッシュログ（Bluetooth 音声中にクラッシュしても PC スピーカーのミュートを解除）、小さな画面 / 高 DPI でスクロールできるリサイズ可能なウィンドウ、完全なキーボード操作、スイッチとスライダーのスクリーンリーダー名。
- **単一ファイル & システムトレイ** — `C:\DS Hub` へのワンクリックインストール（任意）、ポータブルモード、Windows 起動時の自動実行、システムトレイ操作。

## v1.1 の新機能

- **5 言語 UI と自動言語検出** — アプリ本体とインストーラーの完全な多言語対応（`EN`、`TR`、`DE`、`ES`、`JA`）。初回起動時に Windows の表示言語を自動選択します。
- **SHA-256 検証付き自動アップデーター** — 起動時および *設定* から GitHub Releases を確認し、SHA-256 検証後に適用。UAC 昇格後は通常ユーザー権限で再起動し、一時ファイルを自動削除します。
- **セキュリティと安定性の強化** — 管理者権限ヘルパーの厳格化、WinMM オーディオ / HID Overlapped I/O の競合修正、Bluetooth 音声の終了/ミュート制御改善、設定のアトミック保存とクラッシュ保護。
- **UI・アクセシビリティ・ライセンス** — スクロール対応のリサイズ可能ウィンドウ、キーボード操作対応の HSV カラーピッカーとスライダー、タッチパッドタップ精度改善、GPL-3.0 `LICENSE` + `THIRD_PARTY_NOTICES.md`、公式 VB-CABLE リンクへの移行。

## ダウンロード & インストール

1. [**最新リリース**](https://github.com/motorhan/ds-hub/releases/latest) または [**公式サイト**](https://dshub.orhanunal.com.tr/) から **`DSHub.exe`** をダウンロードし、必要に応じて SHA-256 を公開値と照合します。
2. `DSHub.exe` を実行します — .NET ランタイムの別途インストールは不要です。
3. **`C:\DS Hub` にインストール**（デスクトップ / スタートメニューのショートカット、自動起動は任意）または **ポータブル起動** を選びます。
4. 初回起動時に、内蔵の **ViGEmBus** ドライバーがオフラインでインストールされます（UAC 確認 1 回）。
5. *（任意、DS4 の Bluetooth 音声のみ）* DS Hub で **VB-CABLE を入手** をクリックします。[VB-Audio 公式ページ](https://vb-audio.com/Cable/) が開き、インストール後（再起動を求められる場合があります）DS Hub がドライバーを自動検出します。

> **VB-CABLE が同梱されていない理由** — VB-CABLE は VB-Audio Software のドネーションウェアで、ライセンス上サードパーティ製アプリへの同梱が認められていないため、DS Hub は公式ダウンロードページへ案内します。

## ショートカット & コマンドライン

| ショートカット / 引数 | 動作 |
| :--- | :--- |
| `Options + PS`（コントローラー） | Bluetooth コントローラーの電源を即座にオフ / 切断 |
| `DSHub.exe --portable` | インストーラーを表示せずに起動 |
| `DSHub.exe --minimized` | システムトレイに最小化して起動 |
| `DSHub.exe --setup` | インストーラーを開く |
| `DSHub.exe --uninstall` | DS Hub とショートカットを削除（*Windows の設定 → アプリ* からも可能） |

## ソースからビルド

Windows x64 上の **.NET 10 SDK** が必要です:

```powershell
dotnet publish DS4Hub.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```

内蔵のオフライン **ViGEmBus** インストーラーを含む実行ファイルが `publish/DSHub.exe` に出力されます。

### リリースの公開

1. `publish/DSHub.exe` を GitHub リリースに添付します（GitHub はアプリ内アップデーターが検証する SHA-256 `digest` を公開します）。必要に応じて `DSHub.exe.sha256` も添付してください。
2. Web サイト用には exe を `website/downloads/` にコピーし、`website/update-sha.ps1` を実行します — `downloads/DSHub.exe.sha256` を書き出し、サイトに表示されるチェックサムを更新します。

## ライセンス

DS Hub は **[GNU General Public License v3.0](../LICENSE)** のもとで提供されるフリーソフトウェアです。サードパーティ製コンポーネントとそのライセンスは [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) を参照してください。
