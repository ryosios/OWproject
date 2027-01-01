# Stage C6.11　配置の共有、反復、鏡像

[実装仕様](../../UnityCity_Spec_v2.0.md) ｜ [作例シーン](../Assets/UnityCity/StageC611/StageC611.unity)

![Maison の窓と鎧戸](StageC611.png)

## 作例の確認

StageC611.unity を開き、Maison を選択する。変更は City Block の「全体の干渉を検査」で確認し、「適用・隣接を再判定」で確定する。室内配置データは C6.10 から複製している。

- Floor Schedule の Total Height を 0 から 20 に変更する。階高は 4.5 / 3 / 3 / 3 / 3.5 m から 4.5 / 4 / 4 / 4 / 3.5 m に変化する。正面の Upper Wall は2階以上、ほかの壁の Second Floor は2階だけを参照する。
- 正面の Upper Wall → Storey → Window → Shutter Pair が片側の原型。Mirror Modifier を無効にすると片側だけになる。Slats の Array Modifier の個数を変更すると左右両方の羽板が変化する。作例では16窓 × 左右2枚 × 羽板12枚を、1個の羽板の定義から生成する。
- Floors の Array Modifier で最大蹴上げを 0.17 m から 0.18 m に変更する。1階から2階への階段は27段から25段になり、吹き抜けと室内の配置禁止範囲も変わる。

## Reference Layout Group

参照先の Block Transform に追加し、Source に同じ CityBlock の Floor Layout Group または Block Layout Group **コンポーネント**を指定する。参照する側に別の有効な Block Layout Group は置かない。

| 設定 | 動作 |
| --- | --- |
| First / Last | 1始まりの区画番号。Last が0なら最後まで。対象範囲を絞っても元の位置を維持する |
| Fit Target オフ | 参照元の配置軸に沿う寸法・区画の位置を、参照先の最小端を基準にメートル単位で引き継ぐ |
| Fit Target オン | 参照元の全長と参照先の全長の比率で区画と間隔を伸縮する |

残りの2軸は参照先の寸法を使う。各区画に子一式を展開し、参照元のメッシュや色はコピーしない。通常のグループでは生成済みの区画を使用するので、参照元を後ろの兄弟に置いてもよい。反復により参照元の軸長や区画数が複数通りになる場合、無効な参照、循環では適用を止める。従来の Storeys も利用できる。

## Array Modifier と Mirror Modifier

建物内の Block Transform に追加する。部材自身とその子に作用し、複製ごとの GameObject は作らない。生成後の頂点と当たり判定に同じ変換を適用する。

- Array の個数は原型を含む。0始まりの番号 i に対して、移動量とオイラー角は指定値の i 倍、各軸の倍率は指定値の i 乗。Pivot は部材中心からの相対位置。壁面の X が横、Y が上、Z が室内側。倍率は正にする。
- Mirror の反転面は親から渡された区画の中心を基準に、Axis で選んだ軸に沿って Offset だけずらす。Keep Original をオフにすると鏡像だけになる。Array を併用した場合、配列全体を反転する。
- 壁穴自体の反復は従来どおり Layout Group を使う。開口の子に枠や装飾を配置して反復できる。独立した Shape Mesh と Edge Slot の生成経路は今回の複製対象外。

## 階段

Floor Generator と同じオブジェクトに Array Modifier を追加すると、階段用の最小段数と最大蹴上げを指定できる。各階の段数は18、指定最小段数、階高を最大蹴上げで割って切り上げた数の最大値を採用する。最長の階段の段数 × 0.28 m を共通の走行距離とし、踊り場を含めた必要奥行きを検査する。設定なしでは最大蹴上げ 0.18 m、最小18段。階段の位置・幅、床の穴、手すりと歩行制約は建物側が管理する。
