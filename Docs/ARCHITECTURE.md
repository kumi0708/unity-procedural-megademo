# 設計

## 全体の流れ

```mermaid
flowchart LR
  B[Bootstrap] --> C[DemoClock]
  B --> D[DemoDirector]
  B --> A[AudioDirector]
  B --> H[DemoHud / DemoInput]
  C --> D
  A -- 小さな時刻補正 --> C
  D --> S[7 つの DemoScene]
  D --> L[LookController]
  S --> F[ScreenFx]
  S --> G[Gpu / IndirectBatch]
  L --> R[HDRP]
  F --> R
  G --> R
```

起動用シーンには `Bootstrap` が 1 つあるだけで、カメラ、ライト、章、UI は実行時に作ります。

## 時間は 1 つだけ

`DemoClock.Time`（倍精度の秒）が唯一の時刻です。各章の `Evaluate(t)` は時刻だけの関数で、前フレームの状態に頼りません。そのため、任意の時刻へのシーク、一時停止、逆再生、探索中の往復再生が、同じ仕組みで動きます。

- 速度ベクトルに必要な直前の状態は、直前の時刻を渡してもう一度計算します（`_DT` と `_DTP`）。
- 崩壊の剛体計算だけは本来シークできません。読み込み時に 12 秒分を解き、30 Hz のキーフレームとして GPU バッファーに置きます。
- 音楽は曲の再生位置を正とし、ずれを毎フレーム少しずつ時計に戻します。0.12 秒を超えたときだけ音の位置を合わせ直します。
- 探索中は `SetRegion(a, b)` の範囲を往復します。両端では速さを落とし、折り返しを目立たせません。

## 章の一生

`Initialize`（コルーチンで少しずつ生成）→ `Enter` → `Evaluate` / `Seek` / `GetCamera` → `Exit` → `Dispose`

GPU バッファー、メッシュ、マテリアルは章が所有し、`Dispose` で全部手放します。都市と塔は Civilization と Collapse で共有し、参照数で管理します。

## 描画

- 自前のメッシュは `LitTemplate.txt` から作った HDRP Lit シェーダーで描きます。素材ごとに `MDVertex`（変形）と `MDSurface`（質感）だけを書くと、影・深度・GBuffer・モーションベクターの全パスに反映されます。
- 大量の物体は `Graphics.RenderMeshIndirect`、点や軌跡は `Graphics.RenderPrimitives` で描きます。
- `RenderMeshIndirect` はバウンドの中心を物体の原点として扱います。`IndirectBatch` は、バウンドを必ず原点中心に広げてから渡します。
- 空、海、雲、霧、ブラックホール、フラクタルは HDRP のカスタムパスです。`ScreenFx` に登録すると、不透明物の前、後、ポストエフェクト後のいずれかで実行されます。

```mermaid
flowchart LR
  CPU[C# で生成] --> SB[StructuredBuffer]
  SB --> VS[頂点シェーダー: 位置と向き]
  ARGS[IndirectArguments] --> VS
  VS --> GB[GBuffer / 深度 / 速度]
  GB --> HD[HDRP ライティング]
  HD --> CP[カスタムパス: 空・海・霧・SDF]
  CP --> PP[TAA・Bloom・ACES]
```

## 主な GPU バッファー

```mermaid
flowchart TB
  subgraph 起動時に1回
    T[樹木 32B x 30,000]
    P[剛体の姿勢 32B x 約300体 x 361フレーム]
    L[車線の点列と車 600台]
    W[クジラ表面の点 48B x 90,000]
  end
  subgraph 毎フレーム
    I[樹木の番号: CPU が LOD を選んで書く]
    F[魚 48B x 7,000: コンピュートが書く]
  end
  T --> V[頂点シェーダー]
  I --> V
  P --> V
  L --> V
  W --> V
  F --> V
```

## アプリとしての動き

`--demo-*` 引数がないとき（画質指定だけのときを含む）は、アプリとして起動します。設定ファイルを読み、タイトル画面を出します。それ以外の起動はテスト・撮影・計測用で、設定ファイルを読まず、毎回同じ条件で動きます。

| 場所 | 役割 |
|---|---|
| `Runtime/UI/DemoHud.cs` | 画面の構成と遷移 |
| `Runtime/UI/DemoInput.cs` | キーボード、マウス、ゲームパッド。メニュー表示中はカメラを動かさない |
| `Runtime/UI/UiKit.cs` | 色、ボタン、アイコン（ベクター描画）、文字 |
| `Runtime/Core/AppSettings.cs` | 保存する設定と、探索できる 11 か所の定義 |
| `Runtime/Core/CameraDirector.cs` | 監督カメラと自由カメラ。地面や壁の内側に入らない制限は各章の `ClampFree` |

## フォルダー

`Assets/Megademo/Runtime`（実行時）、`Shaders`、`Editor`（CLI から呼ぶ生成とビルド）、`Tests`、`Generated`（コードから作った派生物）、`Scripts`（PowerShell）、`Reports`（ログと計測。Git 対象外）。
