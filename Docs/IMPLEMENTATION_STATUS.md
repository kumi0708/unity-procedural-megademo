# 実装状況

凡例: Done / Partial / Not started / Blocked。数値は実測したものだけを書く。測っていない値は「未計測」とする。

| Phase | 内容 | 状態 | 根拠・残り |
|---:|---|---|---|
| 0 | 環境・HDRP・CLI | Partial | スクリプト作成済み。初回インポート中。Player ビルドは未実施 |
| 1 | Bootstrap・Clock・撮影 | Partial | コード作成済み。描画は未検証 |
| 2 | Mesh/GPU/Material 基盤 | Partial | コード作成済み。テスト未実行 |
| 3 | Life | Partial | コード作成済み。画像は未確認 |
| 4 | 音楽・同期 | Partial | 合成コードと同期処理を作成。未生成・未検証 |
| 5 | Origin・Genesis | Not started | 下書きのみ |
| 6 | Civilization | Not started | |
| 7 | Collapse・Beyond | Not started | |
| 8 | Return・統合 | Not started | |
| 9 | 最適化・テスト・比較 | Not started | |
| 10 | 配布・文書 | Not started | |

## 環境(2026-12-22 に確認)

- Unity CLI 1.0.1、Unity 6000.6.9f1、HDRP 17.6.0。Windows Standalone は Mono のみ(IL2CPP モジュールは未導入)。
- Core i7-9750H、RAM 15.8 GB、GeForce RTX 2060 6 GB。
- 作業中は他アプリが RAM と VRAM の大半を使っている。開始時の空き RAM は約 1 GB、使用中 VRAM は約 3.6 GB。性能値を読むときの前提になる。

## 作業記録

- 2026-12-22: 仕様書を読了。MCP ツール、Editor GUI、外部アート素材は使わずに進めている。
- 2026-12-22: HDRP Water は内部で時間を積算し、外部から任意時刻へシークできない。`Evaluate(demoTime)` の純粋関数性を優先し、海は自前の解析的な波で描く方針にした。
