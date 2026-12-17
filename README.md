# シンセ学習プレイグラウンド

Android 16 と Windows で音を鳴らしながら、最小の信号経路 **VCO → VOLUME → OUTPUT** を学ぶ .NET 10 MAUI / C# サンプルです。

## 学べること

- 4種類の波形による音色の違い
- 周波数（110〜880 Hz）と音の高さの関係
- 振幅と音量の関係
- 音を作って端末の出力へ送るまでの順序

> 端末の音量も小さめにし、イヤホン使用時は特に注意してください。

## 必要な環境

- Windows または macOS
- .NET 10 SDK
- .NET MAUI Android ワークロード
- Android SDK Platform 36（Android 16）
- Windows 10 version 1809（build 17763）以上、または Windows 11
- Android エミュレーター、または USB デバッグを有効にした実機

Visual Studio を使う場合は **Visual Studio 2026（18.0以上）** が必要です。Visual Studio Installer の「変更」で次を追加または更新してください。

- 「.NET マルチプラットフォーム アプリ UI 開発」ワークロード
- 個別のコンポーネントにある .NET 10 SDK
- Android SDK setup（API 36を含む）
- Windows 11 SDK または Windows 10 SDK 10.0.19041.0以上

画像のように「ターゲット Android フレームワーク」が空の場合、ソースではなく、Visual Studio側の .NET 10 Android ワークロードまたはAndroid SDK 36が未導入・未認識です。Visual Studio Installerで上記を修復した後、Visual Studioを再起動してください。

## ビルドと実行

プロジェクトフォルダーで次を実行します。

```powershell
dotnet workload install maui
dotnet workload restore .\SynthLearningApp.csproj
dotnet restore .\SynthLearningApp.csproj
dotnet build .\SynthLearningApp.csproj -f net10.0-android
dotnet build .\SynthLearningApp.csproj -f net10.0-windows10.0.19041.0
```

接続済み端末または起動済みエミュレーターで実行：

```powershell
dotnet build .\SynthLearningApp.csproj -t:Run -f net10.0-android
```

Visual Studio なら `SynthLearningApp.csproj` を開き、Android の実機またはエミュレーターを選んで実行します。

Windowsで実行する場合：

```powershell
dotnet build .\SynthLearningApp.csproj -t:Run -f net10.0-windows10.0.19041.0
```

## Android 16端末へインストール

1. Android端末で「開発者向けオプション」と「USBデバッグ」を有効にします。
2. USB接続後、端末に表示される「このPCからのUSBデバッグを許可」を承認します。
3. Visual Studio上部の実行先から接続端末を選択し、DebugまたはReleaseで実行します。
4. 端末が表示されない場合は `adb devices` を実行し、状態が `device` になっていることを確認します。`unauthorized` なら端末側で許可し直します。

このプロジェクトは `net10.0-android` を使用するため、.NET 10の既定Android APIであるAPI 36（Android 16）をコンパイル対象にします。`AndroidTargetSdkVersion` と `AndroidCompileSdkVersion` も36に固定しています。最小対応はAPI 23です。

## 操作

1. VCO で波形を選びます。
2. 周波数スライダーで音の高さを決めます。
3. VOLUME を低めに設定します。
4. 「音を鳴らす」を押します。再生中にも設定を変更できます。
5. 「音を止める」を押して停止します。

## 構成と将来拡張

- `Core/`：UI や Android に依存しない波形、設定、信号グラフ
- `Audio/ISynthEngine.cs`：UI と音声実装の境界
- `Audio/Oscillator.cs`：独立した波形計算
- `Platforms/Android/AndroidSynthEngine.cs`：Android 標準 `AudioTrack` による PCM 再生
- `Platforms/Windows/WindowsSynthEngine.cs`：Windows `MediaPlayer` によるWAVループ再生
- `MainPage.*`：初心者向けレッスン UI

`StarterSignalGraph` はモジュールと接続をデータで表します。将来は同じデータをラック風 UI とノード接続 UI の両方から扱えます。エンベロープ、フィルター、LFO も音声エンジンの処理ノードとして追加できます。

## 現在の制限

- 単音・モノラルです。
- 波形変更時の補間やエンベロープは未実装です。
- 学習を明快にするため、MIDI、録音、フィルターは含めていません。
- AndroidはストリーミングPCM、Windowsは1秒の波形を再生成してループ再生します。

## トラブルシューティング

- 音が出ない：メディア音量、消音設定、Bluetooth 出力先を確認します。
- SDK エラー：`dotnet workload list` と `dotnet workload repair` を試します。
- 実機が見つからない：`adb devices` で接続と USB デバッグ許可を確認します。
- Androidターゲット候補が空：Visual Studio InstallerでMAUI、.NET 10 SDK、Android SDK 36を追加・修復します。
- Windowsターゲットが出ない：Windows SDK 10.0.19041.0以上を追加し、プロジェクトを再読み込みします。
