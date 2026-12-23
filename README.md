# Beyond the Editor

[English](README.en.md)

Unity 6 / HDRP で作った、3 分間のリアルタイム・メガデモです。モデル、テクスチャ、アニメーション、音楽の素材ファイルは 1 つも使っていません。形状・質感・動き・音のすべてを C# と HLSL から計算しています。

![ザトウクジラ](Docs/Images/life.jpg)

Windows アプリとして起動でき、映像の鑑賞だけでなく、各シーンの中を自由視点で飛び回れます。

## 遊ぶ

`Builds/Release/BeyondTheEditor.exe`、または配布 ZIP の中の同名ファイルをダブルクリックします。

| メニュー | 内容 |
|---|---|
| はじめから鑑賞する | 7 章・180 秒を通して鑑賞 |
| 自由に探索する | 11 の場所を自由視点で移動。時間を止めたり戻したりもできる |
| 章を選ぶ | 好きな章から再生 |
| 設定 | 画質、解像度、音量、言語、視点感度、点滅の軽減、FPS 表示 |
| アプリ情報 | ビルド環境、実行環境、コンテンツの数、アプリの構成 |

左上に FPS と 1 フレームの時間が出ます。`I` キーでいつでもアプリ情報を開けます。

探索中は `W A S D` で移動、`Q` `E` で下降・上昇、ドラッグで見回し、ホイールで速さの変更、`Space` で時間の停止ができます。映像の途中で `R` を押すと、その場から自由視点に切り替わります。全操作は[同梱の説明書](Docs/PLAYER_README.txt)にあります。

## 7 つの章

| 時刻 | 章 | 見どころ |
|---|---|---|
| 0:00 | Origin | 100 万の星の渦巻銀河、光線を曲げて描くブラックホール |
| 0:20 | Genesis | 惑星から渓谷・森・海岸へ。侵食地形と 6 種の樹木 |
| 0:50 | Life | ザトウクジラと 7,000 匹の魚群 |
| 1:20 | Civilization | 1,200 棟、600 台の車、1,500 人の歩行者が動く雨の夜の都市 |
| 1:50 | Collapse | 300 個の破片に割れる塔と、その巻き戻し |
| 2:20 | Beyond | 64 隻の艦隊から、数式だけでできたフラクタル回廊へ |
| 2:50 | Return | すべてが光の点に戻る |

| | |
|---|---|
| ![Origin](Docs/Images/origin.jpg) | ![Genesis](Docs/Images/genesis.jpg) |
| ![Civilization](Docs/Images/civilization.jpg) | ![Collapse](Docs/Images/collapse.jpg) |
| ![Beyond](Docs/Images/beyond.jpg) | ![Return](Docs/Images/return.jpg) |

画像はすべてビルド済みアプリの画面です。

## 作り方を見る

映像中に `G` を押すと生成過程、`T` を押すと技術情報が出ます。クジラなら、断面曲線 → リング → 三角形 → ひれ → 素材 → 泳ぎ → 粒子の順に組み上がります。

![クジラのワイヤーフレーム](Docs/Images/life-wireframe.jpg)

## ビルド

Unity 6000.6.9f1（Windows Build Support）と PowerShell 5.1 以降が必要です。Editor の画面操作は要りません。

```powershell
powershell -File Scripts/setup.ps1
```
```powershell
powershell -File Scripts/build.ps1
```
```powershell
powershell -File Scripts/test.ps1
```

## 文書

- [設計](Docs/ARCHITECTURE.md)
- [使った手法](Docs/TECHNIQUES.md)
- [ビルド・テスト・撮影の手順](Docs/BUILD.md)
- [UE5 との比較](Docs/COMPARISON_UE5.md)
- [実装状況と実測値](Docs/IMPLEMENTATION_STATUS.md)
