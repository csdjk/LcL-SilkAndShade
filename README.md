# Silk & Shade

**English** · [简体中文](Docs/Readme/zh-Hans.md) · [繁體中文](Docs/Readme/zh-Hant.md) · [日本語](Docs/Readme/ja.md) · [한국어](Docs/Readme/ko.md) · [Français](Docs/Readme/fr.md) · [Deutsch](Docs/Readme/de.md) · [Español](Docs/Readme/es.md) · [Português](Docs/Readme/pt.md) · [Русский](Docs/Readme/ru.md)

A Unity URP demo of stylized character rendering and real-time fabric interaction. Pull down the cuff of a stocking to see how the pattern follows each fold.

**[Try the WebGL demo](https://csdjk.github.io/LcLGenshinImpact/viewer/)** · [Windows wallpaper (x64)](https://github.com/csdjk/LcL-SilkAndShade/releases/latest) · [Download video (MP4, 25.8 s)](https://raw.githubusercontent.com/csdjk/LcL-SilkAndShade/main/Docs/Demo/demo.mp4)

<p>
  <img width="49%" src="Docs/Demo/overview.jpg" alt="Character and wardrobe controls">
  <img width="49%" src="Docs/Demo/presets.jpg" alt="Fishnet material selected in the wardrobe">
</p>

## Try it in the browser

Use the portraits to switch between Keqing, Yae Miko, Raiden Shogun, Furina, Acheron and Jingliu. Choose a language under **文A**. Your browser remembers it.

- **[Try Furina](https://csdjk.github.io/LcLGenshinImpact/viewer/#Furina)** Choose **White** for long hair or **Blue** for short hair. You can then switch hairstyles independently. Drag the background to turn Furina around and watch her hair sway.
- **Rain** Turn on rain, then click **Rain** beside the switch to adjust drop density, size, speed, trail length, wetness and highlights.
- **Fabric and motion** Vary the force and direction of a pull to change the shape of a tear. Tug Yae Miko’s hair, sleeves or earrings and release to see them spring back.

<details>
<summary>Watch the demo and inspect the fabric up close</summary>

https://github.com/user-attachments/assets/b28c2343-26a4-40f8-928a-6ecaea6086d0

<p>
  <img width="49%" src="Docs/Demo/stretch.jpg" alt="A tear forming as the fabric stretches">
  <img width="49%" src="Docs/Demo/fold.jpg" alt="Folds below a double-striped cuff">
</p>

</details>

## Windows wallpaper

The character follows your cursor with her eyes as you move it across the desktop. Hold `Ctrl` and drag to rotate the character, or hold `Ctrl` and scroll to zoom. Double-click the tray icon or press `Ctrl + Alt + W` to open the controls. Quit to restore your desktop.

[Installation and controls (Chinese)](Tools/Wallpaper/README.md)

## Preview fabric in Unity

You can preview the fabric without loading a scene. The repository does not include the character models or the full demo scene.

1. Open the project root in **Unity 2021.3.0f1** and choose **Tools → Silk and Shade → Fabric Preview**.
2. Adjust **Strength** and **Pull angle (degrees)**. Click **Next** to compare tear patterns at the same settings.

[Integration guide (Chinese)](Docs/Integration.md) · [Shaders](Assets/Shaders) · [Fabric and ribbon simulation](Assets/Scripts/Stockings) · [Editor tools](Assets/Editor)

## License

The original code and documentation are available under the [MIT License](LICENSE). Characters, artwork and audio belong to their respective owners. See [third-party notices](THIRD_PARTY_NOTICES.md).

## Star history

<a href="https://www.star-history.com/#csdjk/LcL-SilkAndShade&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date&amp;theme=dark">
    <img alt="GitHub stars over time for LcL-SilkAndShade" src="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date">
  </picture>
</a>
