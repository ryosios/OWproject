# Stage C4　Modifier の共通化

Unity 6000.3.27f2 で [StageC4.unity](../Assets/UnityCity/StageC4/StageC4.unity) を開く。C3 の複製に建物と交差点の例を追加してある。

## 試し方

1. Hierarchy で「Facade C4」を検索する。Roof Modifier の Shape を Flat から Gable に切り替えて「建物を再生成」を押す。Undo で直前の生成結果に戻る。各項目の編集と生成は別々の Undo 操作になる。
2. Opening Modifier の Offset X を変えて再生成する。Floor は 0 が1階、1 が2階。同じ階に有効な手動窓がある間、その階の指定面の自動窓を置換する。複数の窓はコンポーネントを追加する。最後の指定を無効にして再生成すると自動配置に戻る。玄関は残る。
3. Exclude Modifier の Offset と Size で植栽を除く範囲を変更する。選択中の枠は建物のローカル軸に沿う。既存の玄関保護も有効。範囲が植物の箱に触れると除外される。
4. Vertex Color Modifier の Ground または Corner と強度を変える。対象は汚れ対応の壁頂点。元の地際マスクに対し、Max、Min、Add、Multiply を順番に適用する。Opening Edge は開口縁、Material Boundary は開口と床・帯の境界。Falloff は横軸 0 が範囲端、1 が境界上。Plaster は RGBA に対応する。
5. 「Junction C4」を選び、Rounding を変えて「道路を再生成」を押す。C3 の承認済み接続に上書きする例なので、無効化すると元の交差点が復帰する。接続自体を切るには Decision を Ignore にする。

## 新規に取り付ける場合

CityBlock または RoadNetwork 本体か、その下に作った空の GameObject で Add Component → Unity City を使う。Generated と Generated Roads は再生成で置換されるため、そこには置かない。対象は階層を上へたどって最初に見つかる所有者。位置は建物基準で子の位置とオフセットを足す。子の回転と拡縮は使わない。

交差点は RoadNetwork の子を交差位置に置いて Intersection Modifier を追加する。Radius 内の候補を1件に絞り、道路名と枝数を確認して「この候補を承認」→「道路を再生成」。承認済みの枝が変わったときは再確認する。元の道路計画を変更するときは該当 Modifier を一時的に無効化し、Road Network 側で変更を適用してから再承認する。

設定変更は手動で適用する。親 Inspector の未適用の案は選択を変える前に適用すること。削除後は親から再生成する。建物は適用時の値をシーンに保存し、道路は生成済みの形状を保存する。

## 作用順と範囲

Priority の小さい順に処理する。屋根と同じ候補の交差点は大きい値を優先し、同順位の競合はエラー。除外は和集合。窓枠同士の干渉は優先度にかかわらず拒否する。頂点マスクが同順位の場合は階層・コンポーネント順になる。

## 拡張例

[ModifierExamples.unity](../Assets/UnityCity/StageC4/ModifierExamples.unity) を開く。元の C4 とは別のシーン。

- C4 Extended を選択。Wall Target が指定する背面にアーチ状のくぼみがある。Opening Modifier の Kind を Through、Recess、Decoration と切り替え、再生成して奥面と見込みの違いを確認する。Sill は階床からの高さ、Height はアーチの立ち上がりまでの高さ。アーチはさらに幅の半分だけ高くなる。左右の壁では Offset X は建物の Z 方向に働く。
- 同じオブジェクトの Lower Roof は後退部だけを覆う。Offset は軒の高さ補正、Rise は軒から高い側までの差。主屋根を調整するときは Lower Roof を外した別コンポーネントを使う。Clip は元より高い部分に隙間が残り、Extend は元より低い部分で壁が屋根を突き抜けるため、全面を合わせる場合は Fit を使う。
- Appearance Modifier で色調、経年、錆びの可否、RGBA の割当を変更する。既定の効果は錆び、汚れ、塗装剥がれ、埃の順。元の G の地際汚れをゼロにしたい場合は親 CityBlock の地際の汚れを 0 にする。
- Garden の Support は地面 Collider を指定する。Size は XZ の寸法、Max Drop は上下の探索距離。Area は領域内、Border は境界帯、Column は正面柱の根元。1つでも有効なら従来の植栽列を置換する。除外範囲は同じ建物に置く。Road exclusion は道路側の街灯・街路樹を除く。街路樹を試すには Road Network の直下に空のオブジェクトを作り、Street Tree Modifier を追加する。Route Name は空欄で全路線、01 Avenue で大通りのみ。Right は右歩道、Setback は車道端からの距離。道路を再生成し、交差点と Road exclusion の範囲を避けることを確認する。
- テストは EditMode の UnityCity.Tests。ModifierTests と WallModifierTests に保存・再読込、衝突、マスク、除外、復元の検証がある。

現在の制約は統合仕様書の「Stage C4 の実装状況と操作規約」を参照。従来の C1 平屋には適用しない。
