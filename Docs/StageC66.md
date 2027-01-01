# Stage C6.6　壁を親にして組み立てる

Unity 6000.3.27f2 で [StageC66.unity](../Assets/UnityCity/StageC66/StageC66.unity) を開く。Courtyard の Wall_Return を選び、Scene ビューで F を押す。画像は同じ棟を背面の高い位置から見たもの。撮影時のみ他の棟を非表示にした。

![L字の内側と背面の2階にも同じ柵を配置](StageC66.png)

## 3種類のコンポーネント

| 役割 | コンポーネント | 使い方 |
|---|---|---|
| 位置・寸法 | Block Transform | 親区画の Anchor Min / Max、Pivot、Size Delta、Anchored Position を設定。建物と壁の基準寸法は City Block の輪郭から継承する。 |
| 形状 | Block Generator の派生コンポーネント | Wall、Floor、Roof、Block Box、Block Cylinder。Box と Cylinder は任意の子ブロックの範囲に生成。複数部材は子の階層に分ける。 |
| 配置・加工 | Block Modifier の派生コンポーネント | Block Layout Group、Facade Layout Group、Opening、Exclude、Vertex Color、Roof など。Layout は子の割当を決め、開口やマスクは解決した区画に作用する。 |

旧 LayoutBlock のスクリプト GUID と rect の保存項目を引き継いだ。C# で旧構造体 BlockTransform を使っていた箇所は BlockRect、旧コンポーネント LayoutBlock は BlockTransform とする。旧シーンの Generated は編集せず、親の設定に基づいて交換する。

## 階層の例

    Courtyard（City Block + Block Transform）
      Wall_Front（Block Transform + Wall Generator）
        1F Row
        Upper Floors
      Wall_Right
      Wall_Back
      Wall_Left
      Wall_Tip
      Wall_Return
        Window Strip（Block Layout Group）
          Window（Opening Modifier）
            Mullion（Block Box Generator）
            Railing（共有 Prefab）
              Balusters（Block Layout Group）
                Bar（Block Box Generator）
                  Collar
      Floors（Floor Generator）
      Roof（Roof Generator + Roof Modifier）
      Generated（統合メッシュ、Collider、扉）

矩形は Front、Right、Back、Left の4面。L字には張り出し先端 Tip と入隅側 Return が加わる。Back は短くなった主棟背面。各壁の原点は外面の下辺中央。外から見て X は右、Y は上、−Z は外側。壁の子の Anchor は0〜1、厚みは0.2m。階数や輪郭は建物本体で変更し、「適用・隣接を再判定」を押す。壁の Transform は自動更新されるため手動で移動しない。

## 操作

1. 既存の Window Strip を選択し、Block Layout Group の Pitch を変える。Layout Block の旧名称は Block Transform に変更した。「建物を再生成」を押すとその壁の窓と手すりが更新される。
2. 空いた壁に追加する場合は Wall Generator の「窓の反復列を追加」。この操作は原型の追加まで。Window Strip のローカル Y を0、3、6…とすると1階、2階、3階…に移動する。既存の列や玄関に重なる場合は対象の階や余白を変えてから再生成する。自動窓を止めるには Suppress Automatic Windows をオンにする。
3. Window の子に Railing.prefab を配置すると窓ごとに柵が付く。別の壁でも同じ原型を使用できる。配下の Bar の Block Box Generator を外し、Block Cylinder Generator を追加すれば円柱になる。Sides は3〜32。Prefab 全体へ反映する場合は原型側で編集する。
4. GameObject → Unity City → Block Transform で空の領域を作る。子を並べるときは Block Layout Group、形状が必要なときは Generator、開口なら Opening Modifier を付ける。大きさは Scale で変えず、Size Delta や Stretch を使う。
5. 子を持つ Tip / Return が消える輪郭変更は適用を拒否する。子の移行先を決めてから変更する。壁 ID は建物 ID と辺の役割の組。寸法変更では同じ壁オブジェクトを維持する。

## 移行範囲と制約

StageC2、C3、C4、ModifierExamples、C5、C6、C65 の25棟を移行した。C4 初期版の屋根は当時の確定高さを維持する。Stage0、A、B、C1 は別の試作・検証系で、変更していない。以前の操作説明にある 1F Row、Upper Floors、Upper Wall は Wall_Front の下を参照する。

輪郭は従来の矩形、台形、背面に1つの張り出しを持つL字。上階が後退する建物では主棟の幅を基準に区画を作るため、後退分の余白を確保する。床と屋根の Generator は既存の建物生成処理を利用し、壁と同じ自由な子配置はまだできない。土地境界の独立した Plot、自由多角形、任意メッシュの変形は対象外。変更は手動で再生成する。Scene ビュー上の反復プレビュー枠は斜面では建物座標の外接箱になる。

検証は Unity Test Runner の EditMode で UnityCity.Tests を実行。移行後の再生成、Prefab の反復、壁の向き・衝突面、輪郭変更と Undo、円柱の差し替えは [WallHierarchyTests.cs](../Assets/UnityCity/Tests/WallHierarchyTests.cs) にある。
