# Stage C6.13　輪郭から屋根とセットバックを作る

[作例シーン](../Assets/UnityCity/StageC613/StageC613.unity) ｜ [実装仕様](../../UnityCity_Spec_v2.0.md)

## Maison で後退量を変える

![Maison の上階と下屋](StageC613.png)

StageC613.unity には Maison、Courtyard、CornerHouse と Polygon Pavilion がある。3棟の室内データは C6.12 から複製した。

1. Maison の Setback Modifier の Distance を 0.75 m から 0.6 m に変える。City Block の「全体の干渉を検査」→「適用・隣接を再判定」で確定する。
2. 2階以上の右壁が0.15 m外側へ移動する。床・外周帯・最上階の屋根と、1階上端の下屋が追従する。上階の正面窓は Storey の Fixed Count で4列に固定した。Auto Fit では列数が減って窓が広がり、アーチの頂点が上の階と干渉する場合がある。
3. Lower Roof の Roof Modifier で軒高と勾配を変える。下屋は1階上端を基準にした片流れで、作例の Rise は0.42 m。下屋用 Modifier を使うには矩形で壁厚以上の後退が必要。後退をゼロに戻すときは Lower Roof も無効にする。

CityBlock 直下の Setback Modifier は従来の上階右側の後退量を上書きする。無効にすると従来値に戻る。全上階に同じ距離を使い、L字の張り出しと同時には使えない。既存の階段・窓・隣接判定は有効。外壁の全幅を使う Storeys と Floor Schedule 参照では上階区画の横幅も調整する。

## 3棟の主屋根

Roof Generator の Use Contour を有効にすると、最上階の輪郭から屋根を生成する。Roof Modifier の Shape、Offset、Rise で形状・軒高・棟上げを指定する。Roof Generator の Overhang は外側に張り出す軒の幅で、壁際の高さを維持する。Thickness は鉛直厚。Extrude Modifier が有効な場合は Distance の絶対値を優先する。作例では3棟とも軒の出を0.28 mとした。

Courtyard と CornerHouse は左右のL字を維持している。L字は背面に張り出す直交6辺に対応し、陸屋根・寄棟・マンサードを選べる。屋根に壁を合わせる場合は Fit / All とする。建物の輪郭方式で切妻を使うときは壁追従が必要。旧シーンは Use Contour を自動で有効にしない。

## CityBlock を使わない屋根

![八角形のマンサード屋根](StageC613Roof.png)

Polygon Pavilion → Octagonal Roof を選ぶ。Roof Mesh の Perimeter は親の Edge Layout Group。親の輪郭・Size・Height を使用するので、子のローカル位置と回転はゼロ、スケールは1にする。親の「辺を同期」で壁と屋根を更新する。土台 Plinth の Size と再生成は別途設定する。

- Shape を Hip か Mansard に変更し「屋根を再生成」で比較する。作例は高さ3 mの壁に、棟上げ1.75 m、厚み0.14 m、軒の出0.35 m。最高点はローカル Y=4.89 m。
- Perimeter を空にすると自身の Block Transform と Roof Mesh の Size を使う。XZ 平面上に配置し、Polygon、Circle、Reference などを使える。単体では Mesh Renderer にマテリアルを割り当てる。必要なら Mesh Collider を追加して再生成する。
- Setback Modifier を独立した Edge Layout Group に付けると親の辺と連動屋根、Roof Mesh に付けると屋根のみ、独立した Surface Generator に付けると面の輪郭のみを後退させる。Edge は0が全周、1からは反時計回りに正規化した頂点列の各辺。正の Distance で内側へ移す。辺の反転や消滅、自己交差はエラーになる。

## 対応範囲

独立した屋根の陸屋根と切妻は凹形状を含む単純閉輪郭に対応し、切妻の棟はX方向。寄棟・マンサードは凸多角形と背面に張り出す直交L字に対応する。中庭穴付きの屋根、任意の凹多角形の寄棟、自由な多角形の CityBlock、階別・多方向の CityBlock 後退は対象外。単体の屋根は壁の妻面を自動生成しない。軒の隣棟への張り出しは壁同士の接触検査とは別に目視で確認する。
