# Stage C6.5　Hierarchy で組む反復レイアウト

Unity 6000.3.27f2 で [StageC65.unity](../Assets/UnityCity/StageC65/StageC65.unity) を開く。中央の Maison を選び、Scene ビューで正面を見る。

![Maison の窓と柵](StageC65.png)

## 最初に触る場所

1. Maison → Upper Wall → Storey → Window → Railing → Balusters を選択する。Block Layout Group の Pitch を 0.135 から 0.20 に変え、Layout Block の「建物を再生成」を押す。全16窓の縦棒が各13本から9本になる。Bar の子 Collar も一緒に減る。
2. Bar を選択する。Scene に反復位置が表示される。「表示する区画」で黄色の枠を切り替える。選択は確認用で、編集は原型全体に作用する。Bar の Tint や Collar の Size Delta を変え、再生成する。
3. 初期設定で Maison の間口を10mから11mに変更し、「適用・隣接を再判定」。窓幅は約1.73mから約1.98mへ伸び、各窓の縦棒は13本から15本に増える。12mでは窓が各階4列から5列になる。Undo で元に戻る。
4. Balusters に Exclude Modifier を追加し、Size を (0.045, 1, 0.3)、Offset をゼロにして再生成。初期配置では各窓中央の棒と飾りが1組消える。Bar に Vertex Color Modifier を追加して Ground と R を指定すると各棒の下端に錆びを付けられる。

設定変更と再生成は別の Undo 操作。無効化や削除後は親ブロックか建物本体から再生成する。Prefab の変更を別の建物に反映するときはその建物も再生成する。

## 階層

    Maison (CityBlock)
      Upper Wall (Y / FixedPitch、1階を除く)
        Storey (X / AutoFit)
          Window (OpeningModifier)
            Mullion (BlockBoxGenerator)
            Railing (Railing.prefab)
              Deck / Cap / Bottom / Left・Right return / Left・Right post
              Balusters (X / FixedPitch)
                Bar (BlockBoxGenerator)
                  Collar (BlockBoxGenerator)

主棟の正面全体を起点に、上階を3mごとに反復し、各階の横幅から窓の数を決める。Window の解決後の範囲で壁に開口を作る。初期の追加部材は16窓で544個。描画は建物の Shell に統合し、追加の衝突判定は各 Block Box Generator の Collision で選ぶ。実行時も編集原型は残るが、反復個数分の GameObject は作らない。柵は既定では外観用。

## 作成方法

Unity City → Building Studio で Maison を選び「上階を入れ子で作成」をオン。後退なしの2階建て以上が対象。手動なら上階の既存 Row を先に無効にし、CityBlock を選んで GameObject → Unity City → Upper Wall。重複開口は適用時に拒否する。平屋に戻す場合は Upper Wall を先に無効にする。

既存の FacadeLayoutGroup でも Window の Opening Modifier から「反復する柵を追加」を押せる。Courtyard はこの方式。CornerHouse では同じ [Railing.prefab](../Assets/UnityCity/StageC65/Railing.prefab) を使用し、FixedCount で6本に上書きしている。既存シーンの旧 Rail フラグは互換用に残してある。追加ボタンはこのフラグを外す。

独自の構成は GameObject → Unity City の Layout Block と Box で作る。親は CityBlock、正面 Opening Modifier、または Layout Block。途中に通常の空 GameObject を挟まず、グループにしたい親に Block Layout Group を追加する。原型を Project へドラッグして Unity の Prefab として再利用できる。任意の MeshRenderer を複製する機能はない。

| 配置モード | 動き |
|---|---|
| Children | 有効な子を Hierarchy 順に1区画ずつ並べる |
| FixedCount | Count 個の均等区画に子の一式を繰り返す |
| FixedPitch | Pitch を中心間隔、Thickness を区画幅にして両端の余りを均等にする |
| AutoFit | Pitch を目安に個数を求め、余りを全区画へ配分する |

X・Y・Z 軸、Padding、Reverse に対応。Group を付けない親では各子が同じ区画を使う。Anchor Min / Max は親区画内の割合。Pivot はサイズ変更の基準。Size Delta と Anchored Position は m 単位。Stretch ボタンは指定軸のアンカーを0〜1にして差分と位置補正をリセットする。Transform のローカル位置も加算される。ブロックは等倍・回転なし。建物本体は回転可能。正面から外側は −Z。

## 現在の範囲

- 正面壁と窓が起点。任意面・曲線への追従は未対応。展開上限は1棟16,384区画、深さ48。Scene の反復枠は先頭512件と選択中の枠を表示。
- Layout Block と同じオブジェクト上の Opening Modifier は解決した区画を正面開口に使う。Kind / Arch / Depth を指定する。単体の窓用の Floor・幅・下端は使わない。
- Exclude Modifier はその区画中心からの相対範囲で子の生成部材や開口を除外する。Vertex Color Modifier は部材下端の Ground のみ。ほかの建物用 Modifier はレイアウトの外に置く。
- [HierarchyLayoutTests.cs](../Assets/UnityCity/Tests/HierarchyLayoutTests.cs) に反復数・除外・下端マスク・保存再生成・Undo・作成メニュー経由の検証を収録。
