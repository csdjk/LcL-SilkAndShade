# Silk & Shade

[English](../../README.md) · [简体中文](zh-Hans.md) · [繁體中文](zh-Hant.md) · **日本語** · [한국어](ko.md) · [Français](fr.md) · [Deutsch](de.md) · [Español](es.md) · [Português](pt.md) · [Русский](ru.md)

Unity URP でキャラクターのトゥーン表現とリアルタイムの布の動きを試せるデモです。ストッキングの履き口を引き下げて、しわに沿って模様が折り重なる様子を見てみてください。

**[ブラウザで試す](https://csdjk.github.io/LcLGenshinImpact/viewer/)** · [Windows 用の動く壁紙（x64）](https://github.com/csdjk/LcL-SilkAndShade/releases/latest)

**雷電将軍** · 0:33

https://github.com/user-attachments/assets/1ebe75af-dc74-4901-ae2e-7ad2a309cf39

**八重神子** · 0:05

https://github.com/user-attachments/assets/a7537c81-d9e7-43bf-84f6-8a7476256769

**刻晴** · 0:26 · [デモ動画をダウンロード (MP4)](https://raw.githubusercontent.com/csdjk/LcL-SilkAndShade/main/Docs/Demo/demo.mp4)

https://github.com/user-attachments/assets/b28c2343-26a4-40f8-928a-6ecaea6086d0

## ブラウザでの操作

画面上部のアイコンから、刻晴、八重神子、雷電将軍、フリーナ、黄泉、鏡流を選べます。「文A」で表示言語を変更すると、次回も同じブラウザでその設定が使われます。

- **[フリーナで試す](https://csdjk.github.io/LcLGenshinImpact/viewer/#Furina)** 衣装を「白」にするとロング、「青」にするとショートに切り替わります。髪型だけを変えることもできます。背景をドラッグして、後ろから髪の揺れを確認できます。
- **雨** スイッチをオンにして、隣の「雨」を押すと、雨粒の密度、大きさ、流れる速さ、水跡の長さ、濡れ具合、反射の強さを調整できます。
- **布と装飾の動き** 引っ張る強さや方向によって布の裂け方が変わります。八重神子の毛先や袖、耳飾りを引っ張ってから離すと、揺れながら元に戻ります。

<details>
<summary>スクリーンショットと生地の拡大画像を見る</summary>

<p>
  <img width="49%" src="../../Docs/Demo/overview.jpg" alt="キャラクターの全身と衣装メニュー">
  <img width="49%" src="../../Docs/Demo/presets.jpg" alt="網目柄を選んだ状態">
</p>

<p>
  <img width="49%" src="../../Docs/Demo/stretch.jpg" alt="生地を引っ張ったときの裂け目">
  <img width="49%" src="../../Docs/Demo/fold.jpg" alt="二本線の入った履き口の下に寄るしわ">
</p>

</details>

## Windows 用の動く壁紙

デスクトップの何もないところでマウスを動かすと、キャラクターがポインターを目で追います。`Ctrl` を押しながらドラッグで回転、ホイールで拡大・縮小できます。通知領域のアイコンをダブルクリックするか、`Ctrl + Alt + W` で操作パネルを開きます。アプリを終了すると元の壁紙に戻ります。

[インストールと操作方法（中国語）](../../Tools/Wallpaper/README.md)

## Unity で布をプレビューする

リポジトリには布だけをプレビューできるツールが付属しています。キャラクターモデルとデモの完全なシーンは含まれていません。

1. **Unity 2021.3.0f1** でリポジトリのルートを開き、**Tools → Silk and Shade → Fabric Preview** を選びます。
2. **Strength** で強さ、**Pull angle (degrees)** で引っ張る角度を調整します。**Next** を押すと、同じ条件で別の裂け方を比較できます。

[導入ガイド（中国語）](../../Docs/Integration.md) · [シェーダー](../../Assets/Shaders) · [布とリボンのシミュレーション](../../Assets/Scripts/Stockings) · [エディターツール](../../Assets/Editor)

## ライセンス

独自のコードとドキュメントには [MIT ライセンス](../../LICENSE)が適用されます。キャラクター、画像、音声の権利は各権利者に帰属します。詳しくは[出典とライセンス](../../THIRD_PARTY_NOTICES.md)をご覧ください。

## スター数の推移

<a href="https://www.star-history.com/#csdjk/LcL-SilkAndShade&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date&amp;theme=dark">
    <img alt="GitHub での LcL-SilkAndShade の累計スター数" src="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date">
  </picture>
</a>
