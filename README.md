# Beyond the Editor

**日本語** | [English](README.en.md)

Unity 6 / HDRP で作った、3 分間のリアルタイム・メガデモです。モデル、テクスチャ、アニメーション、音楽の素材ファイルは 1 つも使っていません。形、質感、動き、音のすべてを C# と HLSL で計算しています。

![雨の夜の都市](Docs/Images/civilization.jpg)

**[ダウンロード(Windows 64bit、57 MB)](https://github.com/kumi0708/unity-procedural-megademo/releases/latest/download/BeyondTheEditor-win64.zip)** | [リリースの説明](https://github.com/kumi0708/unity-procedural-megademo/releases/latest)

ZIP をすべて展開して `BeyondTheEditor.exe` を開くと始まります。署名のないアプリなので、Windows の警告が出ることがあります。

Windows アプリとして動き、映像を鑑賞するだけでなく、各シーンの中を自由視点で飛び回れます。

- **素材ファイルなし**: 乱数の種が固定なので、毎回同じ世界ができます。
- **すべてが時刻の関数**: どの場面にも一瞬で飛べて、逆再生もできます。
- **Editor の画面操作なし**: 生成、ビルド、テスト、撮影、計測をコマンドだけで行います。

## 7 つの章

| 時刻 | 章 | 見どころ |
|---|---|---|
| 0:00 | Origin | 100 万の星の渦巻銀河、光線を曲げて描くブラックホール |
| 0:20 | Genesis | 惑星から渓谷、森、海岸へ。侵食地形と 8 万本の木 |
| 0:50 | Life | ザトウクジラと 7,000 匹の魚群 |
| 1:20 | Civilization | 1,200 棟、600 台の車、1,500 人の歩行者が動く雨の夜の都市 |
| 1:50 | Collapse | 約 300 個の破片に割れる塔と、その巻き戻し |
| 2:20 | Beyond | 64 隻の艦隊から、数式だけでできたフラクタル回廊へ |
| 2:50 | Return | すべてが光の点に戻る |

| | |
|---|---|
| ![Origin](Docs/Images/origin.jpg) | ![Genesis](Docs/Images/genesis.jpg) |
| ![Life](Docs/Images/life.jpg) | ![Collapse](Docs/Images/collapse.jpg) |
| ![Beyond](Docs/Images/beyond.jpg) | ![Return](Docs/Images/return.jpg) |

画像はすべて、ビルド済みアプリの画面です。数は画質「高」のときの値です。

## 技術

### 時刻だけで決まる世界

各章は `Evaluate(t)` という時刻だけの関数です。前のフレームの状態に頼らないので、シーク、一時停止、逆再生が同じ仕組みで動きます。速度ベクトルに必要な直前の状態も、直前の時刻を渡して計算し直します。

本来は途中から計算できない剛体の崩壊だけは、読み込み時に 12 秒分を解いて記録し、再生時は記録を読みます。

```mermaid
flowchart LR
  T[時刻 t] --> S[章の Evaluate]
  S --> V[頂点シェーダー: 位置と形]
  S --> F[全画面パス: 空・海・霧・SDF]
  C[C# で生成したメッシュとバッファー] --> V
  V --> H[HDRP ライティング]
  H --> F
  F --> P[STP・Bloom・ACES]
```

### Origin: 曲がる光

ブラックホールは絵ではなく、光線を画素ごとに少しずつ進めて求めます。シュワルツシルト解の光の経路 `d²u/dφ² = -u + 3Mu²` に相当する曲がりを加えるので、裏側の円盤が上に回り込んで見えます。銀河の星の軌道も時刻の関数で、CPU は毎フレーム何も更新しません。

### Genesis: 削って作る地形と森

尾根状のノイズに、水滴 32 万粒の水侵食と、崩れる土砂の熱侵食をかけます。標高と傾斜から、岩、草、雪、森の場所が決まります。

| ベースノイズ | 尾根と侵食 | 標高と傾斜 | 植生 |
|---|---|---|---|
| ![](Docs/Images/terrain-1.jpg) | ![](Docs/Images/terrain-2.jpg) | ![](Docs/Images/terrain-3.jpg) | ![](Docs/Images/terrain-4.jpg) |

![森の中](Docs/Images/forest-floor.jpg)

- 6 種の木を、枝の再帰と葉の房のカードで組み立てます。葉の形は、起動時に距離場として焼きます。
- 遠くの木は、実物のモデルを 24 方向から撮った絵に、ディザで溶かしながら切り替えます。撮影も起動時に行います。
- 草、シダ、花、岩は、カメラに追従する格子から頂点シェーダーだけで生やします。

### Life: 断面からできるクジラ

体に沿った断面曲線からリングを作り、つないで表面にします。泳ぎは、背骨に沿って後ろほど大きくなる進行波です。同じ式を CPU にも持ち、GPU の結果と一致することをテストしています。

| 断面曲線 | 三角形とひれ | 法線 | 泳ぎ | 粒子 |
|---|---|---|---|---|
| ![](Docs/Images/life-section.jpg) | ![](Docs/Images/life-wireframe.jpg) | ![](Docs/Images/life-normals.jpg) | ![](Docs/Images/life-swim.jpg) | ![](Docs/Images/life-particles.jpg) |

### Civilization: 平らな壁の奥にある部屋

街は、道路網 → 街区 → 敷地 → 建物の順に、形状文法で作ります。

| 道路網 | 街区 | 建物の外形 |
|---|---|---|
| ![](Docs/Images/city-1-roads.jpg) | ![](Docs/Images/city-2-blocks.jpg) | ![](Docs/Images/city-3-massing.jpg) |

- 窓の奥の部屋にはメッシュがありません。視線と箱の交点から、棚、机、カーテン、人影を式で描きます。
- 濡れた路面には、画面の外にある店や看板も映ります。反射した視線が壁のどこに当たるかを式で求めるためです。
- 車と歩行者は、経路と出発時刻だけを GPU に置き、位置を時刻から求めます。

### Collapse: 割って、解いて、巻き戻す

塔を約 300 のボロノイ領域に切り、剛体計算の結果を記録します。スローモーションと巻き戻しは、記録を読む時刻を変えるだけです。分割後の体積の合計が元の塔と合うことをテストしています。

| ボロノイ分割 | 破片 |
|---|---|
| ![](Docs/Images/collapse-cells.jpg) | ![](Docs/Images/collapse-fragments.jpg) |

### Beyond: 数式だけの回廊

最後の回廊には三角形がありません。Menger 格子の距離場を、最大 128 段のレイマーチで描きます。右の図は画素ごとの評価回数で、黄色いほど多く計算しています。

| 完成画 | 評価回数 |
|---|---|
| ![](Docs/Images/beyond.jpg) | ![](Docs/Images/beyond-steps.jpg) |

### 音

96 BPM、72 小節の曲を、加算合成、FM、ノイズ、遅延、残響の計算で作ります。章の変わり目は小節の頭にそろえ、映像と音のずれを毎フレーム少しずつ直します。

それぞれの詳しい説明は[使った手法](Docs/TECHNIQUES.md)と[設計](Docs/ARCHITECTURE.md)にあります。

## アプリの機能

| タイトル | 場所を選ぶ |
|---|---|
| ![](Docs/Images/title.jpg) | ![](Docs/Images/places.jpg) |
| **自由に探索** | **アプリ情報** |
| ![](Docs/Images/explore.jpg) | ![](Docs/Images/info.jpg) |

| 場面 | 操作 |
|---|---|
| 探索 | `W A S D` 移動、`Q` `E` 下降・上昇、ドラッグで見回し、ホイールで速さ、`Space` で時間を止める |
| 映像 | `←` `→` 5 秒移動、`1`–`7` 章へ移動、`R` その場で自由視点 |
| 仕組みを見る | `G` 生成過程、`T` 技術情報、`I` アプリ情報 |

左上に FPS が出ます。画質、解像度、音量、言語(日本語・英語)、点滅の軽減は設定で変えられます。全操作は[説明書](Docs/PLAYER_README.txt)にあります。

## 性能

GeForce RTX 2060 のノート PC、1920×1080、画質「高」(内部解像度 75% + STP)で、180 秒を 3 回測りました。

| | 1 回目 | 2 回目 | 3 回目 |
|---|---:|---:|---:|
| 平均 fps | 96.9 | 103.4 | 90.9 |
| 1% low | 26.7 | 33.5 | 23.5 |

常に 60 fps を保てるわけではありません。章ごとの値と、落ち込みについて分かっていることは[実装状況](Docs/IMPLEMENTATION_STATUS.md)にあります。

## ビルド

Unity 6000.6.9f1(Windows Build Support)と PowerShell 5.1 以降が必要です。

```powershell
powershell -File Scripts/setup.ps1
```
```powershell
powershell -File Scripts/build.ps1
```

`Builds/Release/BeyondTheEditor.exe` ができます。テストは次のコマンドで実行します。

```powershell
powershell -File Scripts/test.ps1
```

撮影と計測の手順は[ビルド・テスト・撮影](Docs/BUILD.md)にあります。

## フォルダー

| 場所 | 内容 |
|---|---|
| `Assets/Megademo/Runtime` | 章、生成、描画、音、UI の C# |
| `Assets/Megademo/Shaders` | HLSL |
| `Assets/Megademo/Editor` | コマンドから呼ぶ生成とビルド |
| `Assets/Megademo/Tests` | EditMode / PlayMode テスト |
| `Scripts` | ビルド、テスト、撮影、計測の PowerShell |
| `Docs` | 設計と手法の文書 |

## ライセンス

[MIT License](LICENSE) © 2026 shiraiAtu

Unity 本体と Unity のパッケージには、それぞれのライセンスが適用されます。
