# ビルド・テスト・撮影

すべて PowerShell から実行します。Unity Editor の画面は使いません。同じプロジェクトを開ける Unity は 1 つだけなので、プレビュー用サーバーを使った後は止めてからビルドします。

## 準備

- Unity 6000.6.9f1、Windows Build Support（Mono）
- Unity CLI（`unity`）。無い場合は、既定の場所の Editor を探します。

```powershell
powershell -File Scripts/doctor.ps1
```
```powershell
powershell -File Scripts/setup.ps1
```

## ビルドと起動

```powershell
powershell -File Scripts/build.ps1
```
```powershell
powershell -File Scripts/run.ps1
```

初回はシェーダーのコンパイルに時間がかかります。2 回目以降はキャッシュが効きます。`run.ps1` は画質を指定して章の再生から始める開発用です。アプリとして使うときは exe を直接開いてください。

## テスト

```powershell
powershell -File Scripts/test.ps1
```
```powershell
powershell -File Scripts/ui.ps1
```

`test.ps1` は EditMode、PlayMode、ビルド済みアプリの回帰テストを順に実行します。`ui.ps1` は、ビルド済みアプリにマウスとキーの入力を送り、全画面の遷移、自由移動、11 か所の探索を確かめて画面を保存します。

## 撮影と計測

```powershell
powershell -File Scripts/screenshot.ps1 -Plan Scripts/capture-plan.json
```
```powershell
powershell -File Scripts/benchmark.ps1
```

撮影では、真っ黒、真っ白、単色、NaN 由来の異常を自動で検査します。計測は 30 秒の暖機の後、180 秒を 3 回です。

開発中の確認には、常駐する Editor へ撮影を頼む `shoot.ps1` が速く便利です。

```powershell
powershell -File Scripts/shoot.ps1 -Scene Life -Shots "60,64:side,64:side:0.35"
```
```powershell
powershell -File Scripts/preview.ps1 -Stop
```

## 配布

```powershell
powershell -File Scripts/package.ps1
```

ZIP を作り、別フォルダーに展開して起動し、1 枚描けることまで確かめます。
