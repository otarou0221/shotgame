# C# Shooting

C# のコンソールで動くシンプルなシューティングゲームです。

## 遊び方

- 移動: 矢印キー / WASD
- ショット: Space
- 一時停止: P
- 終了: Q / Esc

敵を倒すとスコアが増え、スコアに応じてレベルが上がります。
レベル 3 からショットが 3 方向になります。

## 実行方法

ウィンドウ版を起動する場合は、PowerShell かエクスプローラーから以下を実行します。

```powershell
.\run-window.bat
```

ウィンドウ版は Windows の WinForms で作っています。プロジェクト内の `.dotnet-win` に Windows 用 SDK を入れてあるため、通常は追加設定なしで起動できます。

PowerShell でこのフォルダを開いている場合は、以下で起動します。

```powershell
.\run.bat
```

`run.bat` は日本語パスの文字化けを避けるため、内部で `run.ps1` を呼び出します。
`run.ps1` は WSL の `--cd` オプションでプロジェクトフォルダへ移動してからゲームを起動します。
直接 PowerShell スクリプトを使う場合は、以下でも起動できます。

```powershell
.\run.ps1
```

WSL/Linux のターミナルでこのフォルダを開いている場合は、以下で起動します。

```bash
bash ./run.sh
```

.NET 8 SDK をインストール済みの環境なら、通常の `dotnet run` でも実行できます。

```bash
dotnet run
```

このプロジェクトは `global.json` で .NET 8 SDK を使うようにしています。
SDK が入っているか確認するには、以下を実行します。

```bash
dotnet --list-sdks
```

## C# の環境管理

`uv.lock` は Python 向けの uv が管理するロックファイルなので、この C# プロジェクトでは使いません。
C#/.NET では、SDK は `global.json`、NuGet パッケージは `packages.lock.json` で固定するのが基本です。

`global.json` は .NET SDK の系統をそろえるためのファイルです。
このプロジェクトでは `8.0.100` 以上の .NET 8 SDK を使えるように、`rollForward` を `latestFeature` にしています。

このプロジェクトでは `packages.lock.json` を生成できるように、`ShootingGame.csproj` で `RestorePackagesWithLockFile` を有効にしています。
ウィンドウ版は別プロジェクトなので、ロックファイルは `packages.windows.lock.json` に分けています。
外部 NuGet パッケージを追加したあとに以下を実行すると、依存関係のロックファイルが生成・更新されます。

```bash
dotnet restore
```

CI や配布前に依存関係が勝手に変わらないことを確認したい場合は、以下を使います。

```bash
dotnet restore --locked-mode
```
