# Stage C6.9・C6.10　共通輪郭と面生成

[仕様書](../../UnityCity_Spec_v2.0.md)

## 最初に見る場所

- Assets/UnityCity/StageC69/StageC69.unity の Polygon Pavilion を選択して F キーでフォーカスする。CityBlock を持たない八角形の作例。8辺を別々に編集できる。
- Assets/UnityCity/StageC610/StageC610.unity では同じ作例にアーチ入口と丸窓を追加した。既存の3棟では新しい床・天井を有効化している。各室内レイアウトはシーン固有のコピー。
- Maison は従来の Floor Schedule を使い、1階4.5m、標準階3m×3、最上階3.5m。Courtyard ではL字の凹輪郭を一枚の床として処理する。

![独立した八角形の作例](StageC610.png)

## C6.9　形状を定義して共有する

Block Transform の Shape で Polygon を選び、中心基準で各軸 −0.5〜0.5 の頂点を周回順に入力する。閉じる点を末尾に重複させない。凹形状も使える。Circle は Segments で分割し、縦横の寸法が違う場合は楕円になる。Inherit は祖先、Reference は指定した Block Transform の形状を参照する。参照先のワールド座標はコピーしない。参照循環と自己交差はエラー。

Polygon Pavilion 直下の Cap と Plinth は親を Reference に設定し、それぞれ別の Size で同じ形状を利用する。Shape Mesh の「面を再生成」で反映する。親の Edge Layout Group の Size は XZ 平面上の幅と奥行き。Height と合わせて「辺を同期」で各辺の長さ、中心、向きを更新する。子の Edge Slot は頂点順のインデックスで対応するため、先頭頂点や順序を変えると編集内容の位置が変わる。辺を減らす前に余分な子は親の外へ退避する。同期後に Cap と Plinth も再生成する。

CityBlock の標準外周は矩形・台形・左右L字。共通の辺フレームから従来の面IDに変換し、壁の子と参照を保つ。独立した多角形の作例には建物専用の屋根計算、隣接・室内・階段検証は付かない。

## C6.10　面・厚み・開口

1. 独立した面は Shape Mesh を追加し、Mesh Renderer にマテリアルを指定する。面はローカル XY。必要なら Mesh Collider も付ける。
2. Extrude Modifier の Distance はローカル Z 方向の符号付き距離。0 のときは厚みなしの両面。Offset Modifier は演算前の外周と面位置に作用する。
3. 面の直下に Block Transform と Boolean Modifier を付けた子を作り、Surface Operand を有効にする。子のアンカー、寸法、位置、Shape で演算範囲を指定する。Difference は減算、Union は和、Intersection は交差。兄弟順に計算し、最後に面全体を押し出す。
4. 親の「面を再生成」を押す。作例の Edge_1/Cutout は下辺に接するアーチ、ほかの7辺は円。面を貫通する穴は Mesh Collider も開く。

CityBlock の Floors では Floor Generator の Planar Floors が共通床、Ceiling が最上階の厚さ0.2mの天井。上階床の下面は下階天井を兼ねる。吹き抜けは階段幅と走行距離から差分を取る。従来シーンでは両方とも既定でオフ。変更後は City Block の「適用・隣接を再判定」で更新する。

壁の通常の窓では Surface Operand をオフにし、Difference / Through を使う。建物の窓は従来どおり転落防止用の透明な当たり判定を残す。円・多角形の壁穴は同じ階の同じ面をすべて Through の輪郭開口にし、屋根追従・玄関との混在を避ける。屋根追従、くぼみ、既存窓の装飾などは従来の壁生成処理を併用する。

## 制限

演算は同一平面上の閉輪郭に対して行う。三次元メッシュ間のブーリアンは対象外。1輪郭3〜256頂点、演算全体で1024辺まで。ほぼ重なる辺・極端に小さい隙間は避ける。Profile Generator は元の輪郭に沿って枠を作る。面の演算後にできた全境界を自動で枠に変換する機能は含まない。
