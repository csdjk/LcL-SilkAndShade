# 絲與影 · Silk & Shade

[English](../../README.md) · [简体中文](zh-Hans.md) · **繁體中文** · [日本語](ja.md) · [한국어](ko.md) · [Français](fr.md) · [Deutsch](de.md) · [Español](es.md) · [Português](pt.md) · [Русский](ru.md)

這個 Unity URP 範例展示了風格化角色渲染與即時布料互動。試著往下拖曳襪口，看看條紋如何隨著布料摺疊。

**[線上試玩](https://csdjk.github.io/LcLGenshinImpact/viewer/)** · [Windows 互動桌布（x64）](https://github.com/csdjk/LcL-SilkAndShade/releases/latest)

**雷電將軍** · 0:33

https://github.com/user-attachments/assets/1ebe75af-dc74-4901-ae2e-7ad2a309cf39

**八重神子** · 0:05

https://github.com/user-attachments/assets/a7537c81-d9e7-43bf-84f6-8a7476256769

**刻晴** · 0:26 · [下載示範影片 (MP4)](https://raw.githubusercontent.com/csdjk/LcL-SilkAndShade/main/Docs/Demo/demo.mp4)

https://github.com/user-attachments/assets/b28c2343-26a4-40f8-928a-6ecaea6086d0

## 在瀏覽器中體驗

點選上方的頭像，在刻晴、八重神子、雷電將軍、芙寧娜、黃泉和鏡流之間切換。點選「文A」可切換介面語言，瀏覽器會記住你的選擇。

- **[直接體驗芙寧娜](https://csdjk.github.io/LcLGenshinImpact/viewer/#Furina)** 選「白裝」會換成長髮，選「藍裝」會換回短髮。也可以單獨切換髮型。拖曳空白處轉到背面，就能看見髮束擺動。
- **雨滴** 開啟開關，再點選旁邊的「雨滴」，就能調整雨滴密度、大小、流動速度、水痕長度、濕潤程度和反光強度。
- **布料與回彈** 改變拉扯的力道和方向，觀察破洞形狀的變化。試著拉動八重神子的髮梢、衣袖或耳墜，放手看它們回彈。

<details>
<summary>查看介面截圖與布料特寫</summary>

<p>
  <img width="49%" src="../../Docs/Demo/overview.jpg" alt="角色全身與衣櫥介面">
  <img width="49%" src="../../Docs/Demo/presets.jpg" alt="衣櫥中的網紋材質">
</p>

<p>
  <img width="49%" src="../../Docs/Demo/stretch.jpg" alt="拉伸布料後形成的不規則破洞">
  <img width="49%" src="../../Docs/Demo/fold.jpg" alt="雙條紋襪口下方的皺褶">
</p>

</details>

## Windows 互動桌布

在桌面空白處移動滑鼠，角色的視線會跟著游標移動。按住 `Ctrl` 拖曳可旋轉角色，捲動滾輪可縮放。按兩下系統匣圖示或按 `Ctrl + Alt + W` 開啟控制面板。結束程式即可恢復原本的桌面。

[安裝與操作說明（簡體中文）](../../Tools/Wallpaper/README.md)

## 在 Unity 中預覽布料

專案內附可獨立執行的布料預覽工具。角色模型與完整示範場景未隨專案提供。

1. 用 **Unity 2021.3.0f1** 開啟專案根目錄，選擇 **Tools → Silk and Shade → Fabric Preview**。
2. 調整力道（**Strength**）與拉伸角度（**Pull angle (degrees)**），按 **Next** 比較相同設定下的不同破洞。

[整合指南（簡體中文）](../../Docs/Integration.md) · [著色器](../../Assets/Shaders) · [布料與飄帶模擬](../../Assets/Scripts/Stockings) · [編輯器工具](../../Assets/Editor)

## 授權

原創程式碼與文件採用 [MIT 授權條款](../../LICENSE)。角色、美術和音訊的權利歸各自的權利人所有，詳見[來源與授權](../../THIRD_PARTY_NOTICES.md)。

## Star 成長趨勢

<a href="https://www.star-history.com/#csdjk/LcL-SilkAndShade&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date&amp;theme=dark">
    <img alt="LcL-SilkAndShade 在 GitHub 上的累計 Star 數" src="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date">
  </picture>
</a>
