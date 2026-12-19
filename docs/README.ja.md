<div align="center">

# DS Hub

**Windows向け PlayStation DualShock 4 & DualSense コントローラー管理アプリ**

[![公式サイト](https://img.shields.io/badge/%E5%85%AC%E5%BC%8F%E3%82%B5%E3%82%A4%E3%83%88-dshub.orhanunal.com.tr-4F8CFF?style=flat-square)](https://dshub.orhanunal.com.tr/)
[![リリース](https://img.shields.io/github/v/release/motorhan/ds-hub?style=flat-square&color=4F8CFF)](https://github.com/motorhan/ds-hub/releases/latest)
[![対応OS](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6?style=flat-square)](https://github.com/motorhan/ds-hub/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?style=flat-square)](https://dotnet.microsoft.com/)

🌐 [**公式サイト**](https://dshub.orhanunal.com.tr/) · [English](../README.md) · [Türkçe](README.tr.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **日本語**

</div>

---

## 概要

**DS Hub** は、Windows 上で **PlayStation DualShock 4 (PS4)** および **DualSense / DualSense Edge (PS5)** コントローラーを USB / Bluetooth で管理できる軽量・モダンなデスクトップアプリです。単一のスタンドアロン実行ファイルで、最大 **4台のコントローラー** を同時にサポートします。

## 主な機能

- **マルチコントローラー対応（最大4スロット）** — DualShock 4 (v1/v2)、DualSense、DualSense Edge を USB または Bluetooth で接続し、バッテリー残量・充電状態・レイテンシをリアルタイム表示。
- **仮想コントローラー出力** — ViGEmBus により **Xbox 360 (XInput)** と **DualShock 4** モードを瞬時に切り替え。
- **DualSense (PS5) 専用機能** — L2/R2 独立強度の**アダプティブトリガー**（`オフ`、`抵抗`、`武器`、`振動`、`弓`）、プレイヤー LED、ミュート LED モード、振動モード設定。
- **ライトバーカスタマイズ** — フル HSV カラーピッカー、最近使った色、明るさ調整、LED オフ、バッテリー残量連動カラーモード。
- **タッチパッドマウス** — タッチパッドを Windows マウスとして操作可能（シングルタップ＝左クリック、ダブルタップ＝右クリック、感度調整）。
- **オーディオ & マイク機能** — 3.5mm AUX ヘッドホンおよび内蔵スピーカー出力、**実行ファイル内蔵のオフライン VB-CABLE 仮想オーディオドライバー**による DS4 Bluetooth ワイヤレス音声（ワンクリック導入・未導入時はオーディオメニューをロック）、マイク音量・ミュート、エコー/ノイズ低減、リアルタイム VU メーター、Windows 既定デバイス切り替え。*(Bluetooth マイクの利用には 3.5mm マイク付きヘッドセットが必要です。)*
- **ワンタッチ電源オフ** — Bluetooth 接続中のコントローラーで **`Options + PS`** を押すと即座に電源をオフにします。
- **プロファイル & リアルタイムテスター** — 内蔵プロファイル（`デフォルト`、`FPS`、`レース`）とカスタムプロファイル、デッドゾーン調整、スティック・トリガー・ボタン・振動のライブテスト。
- **単一ファイル & タスクトレイ対応** — .NET ランタイム不要の自己完結型 `DSHub.exe`、`C:\DS Hub` へのワンクリックインストール、ポータブル起動（`--portable`）、自動起動、タスクトレイ操作に対応。

## ダウンロードとインストール

1. [**最新リリース**](https://github.com/motorhan/ds-hub/releases/latest) から **`DSHub.exe`** をダウンロードします。
2. `DSHub.exe` をそのまま実行します（別途 `.NET` ランタイムをインストールする必要はありません）。
3. **ワンクリックインストール**（`C:\DS Hub`＋ショートカット作成）または **ポータブル実行** を選択します。
4. *(仮想コントローラー出力用)* 未導入の場合は [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases) をインストールしてください。
5. *(オーディオ・マイク機能用)* **オーディオ & マイク** タブから内蔵の VB-CABLE ドライバーをワンクリックでオフラインインストールします。

## ショートカット & CLI オプション

| ショートカット / オプション | 動作 |
| :--- | :--- |
| `Options + PS`（コントローラー） | Bluetooth 接続中のコントローラーを即座に切断・電源オフ |
| `DSHub.exe --portable` | インストーラーを表示せずにポータブル起動 |
| `DSHub.exe --minimized` | タスクトレイに最小化して起動 |
| `DSHub.exe --setup` | インストール画面を表示 |
| `DSHub.exe --uninstall` | DS Hub とショートカットをアンインストール |

## ソースからビルド

Windows x64 環境で **.NET 10 SDK** が必要です：

```powershell
dotnet publish DS4Hub.csproj -c Release -r win-x64 --self-contained true `
  -p:RestoreConfigFile=NuGet\NuGet.Config `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```
