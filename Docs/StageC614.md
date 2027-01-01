# Stage C6.14　部材の共有と生成負荷

[作例シーン](../Assets/UnityCity/StageC614/StageC614.unity) ｜ [部材の原型](../Assets/UnityCity/StageC614/Parts) ｜ [仕様書](../../UnityCity_Spec_v2.0.md)

## 部材を探す

StageC614.unity を開き、Maison またはその子を選んで Tools → UnityCity → Parts を開く。検索には名前、階層パス、英語のコンポーネント名が使える。例えば MirrorModifier で鏡像を使う原型を探せる。Generated 以下は一覧から除外する。「Prefab のみ」はインスタンスのルートだけに絞る。行を押すとシーンの原型を選び、「原型」で Project 内のアセットを強調表示する。

「検査・展開数」はその時点の検査結果を表示する。×12 は1個の原型から12個展開されたことを示す。値を変更したら再検査する。「再生成」は建物に保存された寸法と現在の子コンポーネントを使う。City Block の未適用の寸法案がある場合は先に City Block から適用する。

## 部材を追加する

1. 例えば正面の Upper Wall → Storey → Window を選び、Parts で Flower Box を選択する。
2. 「選択中の親に追加」で子に Prefab を追加し、建物を再生成する。窓の反復数だけ花壇が展開される。手すりとの重なりは目視で確認し、必要なら花壇の位置を調整する。
3. 同じ親への同一 Prefab の重複追加を拒否する。生成に失敗した場合は今回の追加を取り消す。追加と再生成は一度の Undo / Redo で操作する。

| 原型 | 配置先 | 作例の使用数 |
| --- | --- | ---: |
| Column | 正面壁の直下。単独の付柱 | 3 |
| Entrance | 正面壁の直下。左右の柱・まぐさ | 3 |
| Door Leaf | 正面壁の直下。扉の見た目 | 3 |
| Cornice | 建物ルート。外周帯 | 3 |
| Flower Box | Window Details など | 3 |
| Shutter Pair | Window Details。固定ピッチの鎧戸 | 3 |
| Tall Shutters | 上階の Window。羽板の配列 | 1 |
| Awning | Window Crown。アーチ上端に配置 | 1 |

従来の Railing.prefab も継続使用する。既存の部材と同じ役割のアンカーがある場合は、その部材を編集する。原型の共通設定は Prefab Mode、棟別の変更はインスタンスの Override を使う。原型変更後は影響する各棟を再生成する。既存の生成済みメッシュを自動で書き換えない。移行対象は作例3棟の複製で、C6.13以前のシーンと室内データは維持する。

## 生成時間

Unity 6000.3.27f2、Windows 11、Ryzen 9 7900X、RTX 4070 SUPER。Editor バッチモード、Direct3D 11。各棟2回の準備後に11回測定した中央値（ms）。同一の C6.13 シーンで変更前と変更後を比較し、移行後の C6.14 は別に測定した。

| 棟 | C6.13 変更前 | C6.13 変更後 | 短縮率 | C6.14 移行後 |
| --- | ---: | ---: | ---: | ---: |
| CornerHouse | 26.94 | 17.67 | 34.4% | 16.58 |
| Courtyard | 22.30 | 16.07 | 27.9% | 14.41 |
| Maison | 33.83 | 24.66 | 27.1% | 22.86 |

| 棟 | 設定・区画の解決 前→後 | 頂点・面の構築 前→後 | Unity Mesh 作成 前→後 |
| --- | ---: | ---: | ---: |
| CornerHouse | 11.26 → 3.93 | 9.18 → 6.08 | 6.17 → 7.63 |
| Courtyard | 10.12 → 3.81 | 7.27 → 5.15 | 4.96 → 7.12 |
| Maison | 14.77 → 6.33 | 12.43 → 9.60 | 6.59 → 8.66 |

1回の展開中だけ部材ごとのコンポーネントを再利用し、面で共通の色計算を頂点ループの外に移した。部材数に合わせて頂点リストを事前確保する。手動開口は既存の ModifiedWall に集約し、旧正面生成にあった到達しない重複処理を削除した。旧来の自動窓・装飾は移行前シーンのために維持する。

計測対象は階高解決、ShellSettings.Capture、建物・扉の形状構築、描画・衝突用 Mesh の作成。工程別の中央値と合計の中央値は独立に求めた。Mesh 作成単体は遅くなった。別実行の差を Prefab 自体の速度改善とはみなさない。CSV の allocated_bytes はこの環境で全件0を返しており測定不能。割り当てゼロを意味しない。隣接検査、Undo、オブジェクト交換、Collider の調理、描画・入室時の負荷は対象外。S11 の規模試験は別途実施する。

[変更前](StageC614Before.csv) ｜ [変更後](StageC614After.csv) ｜ [Prefab 移行後](StageC614Prefabs.csv) ｜ [実行環境](StageC614Environment.txt)

再計測は Editor の GenerationBench.After と GenerationBench.Prefabs を -executeMethod で個別に実行する。Before は変更前コードで取得した記録であり、現在のコードで同じシーンを測っても変更前の状態にはならない。
