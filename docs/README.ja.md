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

**DS Hub** は、Windows 上で **PlayStation DualShock 4 (v1 / v2)** および **DualSense / DualSense Edge (PS5)** コントローラーを USB / Bluetooth で管理できる軽量・モダンなデスクトップアプリです。**オフラインドライバー内蔵**の単一スタンドアロン実行ファイルで、最大 **4台のコントローラー** を同時にサポートします。

## 主な機能

- **オフラインドライバー自動セットアップ** — **ViGEmBus v1.22.0** と **VB-CABLE** の両方を `DSHub.exe` に内蔵。初回起動時に不足ドライバーを 1 回の UAC 承認で自動的にオフラインインストールします。
- **ハードウェア自動判別 UI** — **DualShock 4 v1**、**DualShock 4 v2**、**DualSense**、**DualSense Edge** および USB / Bluetooth 接続を自動判別し、対応するタブやオーディオ設定のみを動的に表示します。
- **動的マルチコントローラーバー（最大4台）** — スクロールバーのない固定サイズウィンドウで、接続中のコントローラーのみをモデル・接続方式・バッテリー残量・ライトバー色付きで表示します。
- **仮想コントローラー出力** — ViGEmBus により **Xbox 360 (XInput)** と **DualShock 4** モードを瞬時に切り替え。
- **DualSense (PS5) 専用機能** — L2/R2 独立強度の**アダプティブトリガー**（`オフ`、`抵抗`、`武器`、`振動`、`弓`）、プレイヤー LED、ミュート LED モード、振動モード設定。*(DualSense / Edge 接続時のみタブが表示されます。)*
- **ライトバー & 20%刻み5段階バッテリー連動色** — フル HSV カラーピッカー、最近使った色、明るさ調整、LED オフ、**20%刻み（81–100%、61–80%、41–60%、21–40%、0–20%＋充電表示）**の自動バッテリーカラーモード。
- **タッチパッドマウス** — タッチパッドを Windows マウスとして操作可能（シングルタップ＝左クリック、ダブルタップ＝右クリック、感度調整）。
- **オーディオ & マイク機能** — **DS4 v2** および **DualSense / Edge** のネイティブ USB オーディオ（DualSense 内蔵マイク・3.5mm AUX マイク・エコー/ノイズ低減 DSP 対応）と、内蔵 **VB-CABLE** による DS4 Bluetooth ワイヤレス音声。*(Bluetooth マイクには 3.5mm マイク付きヘッドセットが必要です。)*
- **ワンタッチ電源オフ** — Bluetooth 接続中のコントローラーで **`Options + PS`** を押すと即座に電源をオフにします。
- **プロファイル & リアルタイムテスター** — 内蔵プロファイル（`デフォルト`、`FPS`、`レース`）とカスタムプロファイル、デッドゾーン調整、モデル対応のスティック・トリガー・ボタン・振動ライブテスト。
- **5言語対応 UI & インストーラー** — インストール時や設定画面から **English**・**Türkçe**・**Deutsch**・**Español**・**日本語** をリアルタイムに切り替え可能。
- **起動時アップデート確認** — 起動時に GitHub Releases の最新バージョンを自動確認し、新しい版があればコンパクトな画面からワンクリックで更新できます。
- **単一ファイル & タスクトレイ対応** — .NET ランタイム不要の自己完結型 `DSHub.exe`、`C:\DS Hub` へのワンクリックインストール、ポータブル起動（`--portable`）、自動起動、キーボードフォーカス表示、タスクトレイ操作に対応。

## ダウンロードとインストール

1. [**最新リリース**](https://github.com/motorhan/ds-hub/releases/latest) または [**公式サイト**](https://dshub.orhanunal.com.tr/) から **`DSHub.exe`** をダウンロードします。
2. `DSHub.exe` をそのまま実行します（別途 `.NET` ランタイムやドライバーの手動ダウンロードは不要です）。
3. **ワンクリックインストール**（`C:\DS Hub`＋ショートカット作成）または **ポータブル実行** を選択します。
4. 初回起動時に DS Hub が未導入のドライバーを自動検出し、内蔵の **ViGEmBus** と **VB-CABLE** を 1 回の UAC 承認でオフラインインストールします。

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
