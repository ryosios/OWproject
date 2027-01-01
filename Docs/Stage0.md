# UnityCity 段階0（S35〜S38）

1. Unity 6000.3.27f2 で Assets/UnityCity/Stage0.unity を開く。Play は不要。
2. Hierarchy で Building を選び、Scene ビューで F を押す。正面はローカル +Z 側。
3. Building Definition の Width (m) を 12 から 15 に変えて Enter。Panel width が 2.800 m から 3.800 m になる。水色の矢印をドラッグしても幅が変わる。
4. Ctrl+Z で 12 m、Ctrl+Y で 15 m に戻る。移動と回転は Building の Transform を使い、Scale は 1 のままにする。
5. Rebuild を数回押し、4壁と3部材が増えないことを確認する。保存して開き直しても寸法と建物IDが残る。

別の建物は Tools → UnityCity → Create Stage 0 Building で作成する。直接複製した場合は重複IDを検出して更新を停止する。部材IDは建物IDと固定の辺名またはパネル番号の組。生成部材の位置と寸法は再生成で上書きされる。

試作の固定値は壁厚0.2 m、左右余白各0.5 m、間隔1 m、各スロットの左右余白各0.1 m。矩形と直線辺だけを扱う。

保存済みのSceneを開き、Window → General → Test Runner の EditMode で UnityCity.Tests を実行する。保存・再読込テストは一時Sceneを使用する。
