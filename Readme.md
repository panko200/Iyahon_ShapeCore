ISHコア  
製作者：Panko200  
配布場所：https://github.com/panko200/Iyahon_ShapeCore

## 概要

Aeのシェイプ系統のエフェクトを再現しようと奮闘したものです。

## 使用方法

映像エフェクトが2つほど追加されます。「シェイプISH」の欄にすべてのエフェクトが入っています。Coreでは、超基本的なエフェクトのみが入っています。  
Coreがないと、後に紹介するISH系統のプラグインは動作しません。つまりは本プラグインは前提プラグインです。  
「ISH 1. シェイプ抽出」ISH系統のエフェクトをかけるときは、必ず最初にこのエフェクトをつけてください。  
「ISH 3. 描画: 通常」 ISH系統のエフェクトを描画するときのエフェクトです。なにも加工はされません。必ず[3.]のエフェクトを最後につけてください。  
このISH系統で追加されるエフェクトには、[1.][2.][3.]の系統のエフェクトが追加されます。必ず、[1.]=>[2.]=>[3.]の順でエフェクトを適用してください。

[1.]シェイプ抽出で、アイテムのラスター画像からベクターに無理やり変換します。  
[2.]いっぱい追加されるやつです。2.は重ね掛け(例:1.2.2.2.3.)が可能です。  
[3.]シェイプでの変形結果を描画するエフェクトたちです。

## アンインストール方法

1. YMM4を起動して`ヘルプ(H)`>`その他`>`プラグインフォルダを開く`をクリックする。
2. YMM4を終了する。
3. `Iyahon_ShapeCore`という名前のフォルダを削除する。

## 注意点

必須ランタイム: Microsoft Visual C++ 2015-2022 Redistributable (x64)  
未インストールの場合、プラグインは動作しません。また、ISH系統のその他のエフェクト全てにおいても同様です。

動作確認済みのバージョンは、ゆっくりムービーメーカーv4.49.1.0です。

必ず、[1,]=>[2.]=>[3.]の順でエフェクトを適用してください。

他のSkiaSharpを使うプラグインと、使用するバージョンが違う場合、プラグインが競合する可能性があります。試してないけど。

## アップデート内容

v0.1.0  
公開

v0.1.1  
安定性向上

v0.1.2  
安定性向上2

## ISH系統のその他のエフェクト

ISHコア[1.][3.] : https://github.com/panko200/Iyahon_ShapeCore

ISHパンク膨張[2.] : https://github.com/panko200/ISHShapeModifierPuckerBloat  
ISHジグザグ[2.] :https://github.com/panko200/ISHShapeModifierZigZag  
ISHウィグル[2.] :https://github.com/panko200/ISHShapeModifierWiggle  
ISHラフ[2.] :https://github.com/panko200/ISHShapeModifierRoughen  
ISHパスのオフセット[2.] :https://github.com/panko200/ISHShapeModifierOffsetPaths

ISHパスのトリミング[3.] :https://github.com/panko200/ISHShapeRenderTrimPaths  
ISHベガス[3.] :https://github.com/panko200/ISHShapeRenderVegas  
ISHグラデーションストローク[3.] :https://github.com/panko200/ISHShapeRenderGradientStroke  
ISHリピーター[3.] :https://github.com/panko200/ISHShapeRenderRepeater

## ライセンス

このプラグインは、以下のオープンソースライブラリを使用しています。

BitmapToVector

- License: GNU GPL v3.0

SkiaSharp

- License: MIT License

また、このプラグイン自体のライセンスは、  
GPL-3.0-or-later  
となります。

[GPL-3.0-or-later](./LICENSE)
