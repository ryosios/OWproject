# Stage C6.12　外壁の装飾と玄関を編集する

[作例シーン](../Assets/UnityCity/StageC612/StageC612.unity) ｜ [実装仕様](../../UnityCity_Spec_v2.0.md) ｜ [反復と鏡像](StageC611.md)

![Maison の玄関と1階の窓](StageC612.png)

## 作例で試す

StageC612.unity の Maison を選ぶ。室内配置は3棟とも C6.11 から複製した。形や色を変更したら City Block の「全体の干渉を検査」→「適用・隣接を再判定」、または Facade Anchor の「建物を再生成」で反映する。

| Hierarchy の検索名 | 編集する部材 | 操作例 |
| --- | --- | --- |
| Column → Pilaster | 付柱 | Base と Capital の Block Layout Element の Preferred を変える。残りは Shaft が吸収する |
| Entrance | 玄関の左右の付柱とまぐさ | Pilaster は片側の原型。Mirror Modifier が玄関中心から反転する。Cornice の奥行きを変更できる |
| Door Leaf | 可動扉 | Panels の Count、Border、Inset、Handle の寸法や色を編集する |
| Window Details → Shutter Pair | 鎧戸 | Slats の Fixed Pitch で羽板間隔を変える |
| Window Details → Flower Box | 花壇 | Plants の Auto Fit の Pitch、Bloom の色を変える |
| Window Crown → Awning | 日除け | Stripe の Tint を変える。Canvas の Part Rotation の X が傾き。角度変更時は Valance の位置も合わせる |

Window Details と Window Crown は開口の直下に置く。前者は窓台からアーチの起点まで、後者は Include Crown を有効にしてアーチ頂点までを使う。子の原型は窓の数だけ展開される。Maison の1階には日除けを追加し、上階の鎧戸は C6.11 の原型を維持した。日除けは9個の Stripe を横に均等配置している。

## 既存シーンに導入する

1. 保存済みのシーンで City Block を適用し、正面壁が生成されていることを確認する。
2. 対象の建物またはその子を選び、GameObject → Unity City → Expand Facade Parts を実行する。選択した建物に部材を追加し、隣接関係を再判定する。Undo で戻せる。
3. 正面壁の直下に Column、Entrance、Door Leaf が追加される。既存の Facade Layout Group 配下の Opening Modifier は Detail のフラグから原型を作る。既にアンカーがある箇所は再展開しない。旧設定にない部材は作例から該当する子をコピーできる。

展開時に色や装飾の種類を原型へコピーする。以降の見た目は子部材で編集する。元の Detail は鎧戸の余白計算と従来描画への復帰に使う。Window Details または Window Crown の片方でも有効なら、その開口の旧装飾一式を描画しない。両方を無効にすると従来の装飾に戻る。Column、Entrance、Door Leaf も個別に無効化できる。旧シーンはこのメニューを使うまで従来の生成方法を維持する。

## 生成と制約

- Facade Anchor は既存の付柱位置、玄関中心、扉、配置済み窓を子の配置区画に変換する。柱の構成は縦の Elements、鎧戸と玄関の柱は Mirror、花は Auto Fit で決める。Part Rotation は部材中心を支点に子も含めて回転する。壁穴そのものの回転には使えない。
- 扉は左吊りを原型にする。右吊りでは取っ手を含めて左右が反転する。Box / Cylinder と通常の Block Layout Group を使用する。扉の見た目を1枚のメッシュにまとめ、既存の Hinge に取り付ける。Generated 以下のメッシュは再生成で置き換わるため、編集は正面壁の Door Leaf で行う。
- 玄関の開口、幅1m・高さ2.2m・厚さ0.05mの扉の Collider、開閉角、室内への切り替えは既存の仕組みを使う。装飾の形に合わせて扉の当たり判定は変化しない。大きく張り出す意匠は実際に開閉して確認する。
- 自動展開は標準の正面壁と Facade Layout Group の窓列が対象。任意のメッシュや既に Block Transform で構成された窓を分解する機能は含まない。
