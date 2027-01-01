# Stage C6.7・C6.8　輪郭と階高を編集する

Unity の Assets/UnityCity/StageC67/StageC67.unity は従来の階高で輪郭生成を確認するシーン。StageC68/StageC68.unity は同じ3棟のうち Maison に可変階高を加えたシーン。各棟の室内レイアウトはシーンごとに複製している。変更後は City Block で「全体の干渉を検査」→「適用・隣接を再判定」を実行する。

![Maison の生成結果](StageC68.png)

## C6.7　窓と装飾帯

Maison の正面壁の Upper Wall → Storey → Window を開く。

- Window の Block Transform で Shape を Arch から Rectangle に切り替える。矩形の上辺がアーチの起点で、半円部は幅の半分だけ上に伸びる。Boolean Modifier は従来の Opening Modifier と同じ壁の分割処理を使う。Through は壁を貫通し、転落防止用の透明な当たり判定が残る。Recess はくぼみ、Decoration は表面のみ。
- Frame と Glass は Shape が Inherit で、親に全面ストレッチする。Frame の Profile Generator は輪郭に沿って矩形断面を一周させる。Offset Modifier の Contour は正で外側、負で内側。Normal は部材中心から壁の外向きが正。作例では壁厚0.2mの中心から0.1m移して外壁面に枠を置く。Glass の Surface Generator は両面の着色面で、透過シェーダーは使っていない。
- 建物直下の Cornice は Footprint と Profile Generator を組み合わせる。Floor Offsets に各階上端からの高さを列挙し、二本の帯を作る。Width は外への張り出し、Depth は上方向の厚み。矩形・台形・上階後退・左右のL字に追従する。全周を対象とし、旧来の面別の帯はこの生成中だけ止める。
- 反復する窓ごとの GameObject は増えない。既存の Opening Modifier と旧枠、旧帯も引き続き利用可能。現段階の減算対象は壁上の矩形と半円アーチ。任意メッシュ同士の演算、L字の面充填、自由断面には未対応。

## C6.8　階数と階高

Maison → Floor Schedule の直下に Block Layout Element を並べる。単位は m。順序は下階から上階。

| 子 | Mode | Preferred | Repeat |
| --- | --- | ---: | ---: |
| Ground | Fixed | 4.5 | 1 |
| Typical | Flexible | 3 | 3 |
| Top | Fixed | 3.5 | 1 |

Total Height が0なら合計17m。20にすると中間3階に差分が均等に配分され、4.5 / 4 / 4 / 4 / 3.5m。階高は床上面間の距離で、中間階の室内有効高は上階床厚0.2mを引く。全体は1〜12階、各階3〜5m。設定がない場合は従来の3m単位。接する側壁は階高を揃える。

各 Wall の Block Layout Group を Storeys にすると、同じ階高表を参照する。First Floor は1始まりで Last Floor の0は最上階を表す。正面は2階以上、側面の Second Floor は2階だけを対象とする。各区画の中では既存の横方向 AutoFit や柵の FixedPitch を併用できる。旧シーンの固定ピッチは自動変更しない。階高表に移行するときは階高分の手動移動・余白を解除する。

一般の X/Y/Z 配列では Elements を使う。Fixed は Preferred、Flexible は Preferred に残りを Weight 比で増減、FitContent は子の Block Transform の対象軸の固定寸法を使うため、その軸のアンカーは揃える。Min と Max で制限し、Max の0は上限なし。Ignore Layout の子は区画を消費せず親全体を参照する。固定長と余白が合わないときは適用を止める。

直階段は各階で18段以上、蹴上げ0.18m以下とし、最長の階段に合わせて共通の吹き抜けを確保する。必要な奥行きは段数×0.28m＋2.8m以上。作例の1階は25段で奥行き11m。床・壁・屋根・階段・室内の Floor 番号・装飾帯は同じ累積高さから生成する。
