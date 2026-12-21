# 丝与影 · Silk & Shade

[English](../../README.md) · **简体中文** · [繁體中文](zh-Hant.md) · [日本語](ja.md) · [한국어](ko.md) · [Français](fr.md) · [Deutsch](de.md) · [Español](es.md) · [Português](pt.md) · [Русский](ru.md)

用 Unity URP 演示风格化角色渲染与实时织物交互。试着往下拖动袜口，看看条纹怎样随着布料折叠。

**[在线试玩](https://csdjk.github.io/LcLGenshinImpact/viewer/)** · [Windows 交互壁纸（x64）](https://github.com/csdjk/LcL-SilkAndShade/releases/latest)

**雷电将军** · 0:33

https://github.com/user-attachments/assets/1ebe75af-dc74-4901-ae2e-7ad2a309cf39

**八重神子** · 0:05

https://github.com/user-attachments/assets/a7537c81-d9e7-43bf-84f6-8a7476256769

**刻晴** · 0:26 · [下载演示视频 (MP4)](https://raw.githubusercontent.com/csdjk/LcL-SilkAndShade/main/Docs/Demo/demo.mp4)

https://github.com/user-attachments/assets/b28c2343-26a4-40f8-928a-6ecaea6086d0

## 在网页里试一试

点击顶部头像，在刻晴、八重神子、雷电将军、芙宁娜、黄泉和镜流之间切换。点击「文A」切换界面语言，浏览器会记住你的选择。

- **[直接体验芙宁娜](https://csdjk.github.io/LcLGenshinImpact/viewer/#Furina)** 选「白装」会换成长发，选「蓝装」会换回短发。发型也可以单独切换。拖动空白处转到背面，就能看到发束摆动。
- **雨滴** 打开开关，再点旁边的「雨滴」，可以调节雨滴密度、大小、流动速度、水痕长度、湿润程度和高光强度。
- **织物与回弹** 从不同方向拉伸布料，改变力度，观察破口形状的变化。试着拉动八重神子的发梢、衣袖或耳坠，再松手看它们回弹。

<details>
<summary>查看界面截图和织物特写</summary>

<p>
  <img width="49%" src="../../Docs/Demo/overview.jpg" alt="角色全身与衣橱界面">
  <img width="49%" src="../../Docs/Demo/presets.jpg" alt="衣橱中的网纹材质">
</p>

<p>
  <img width="49%" src="../../Docs/Demo/stretch.jpg" alt="拉伸面料后形成的不规则破口">
  <img width="49%" src="../../Docs/Demo/fold.jpg" alt="双条纹袜口下方的褶皱">
</p>

</details>

## Windows 交互壁纸

在桌面空白处移动鼠标，角色会转头看向指针。按住 `Ctrl` 拖动可旋转角色，滚动滚轮可缩放。双击托盘图标或按 `Ctrl + Alt + W` 打开控制面板。退出程序即可恢复原桌面。

[安装与操作说明](../../Tools/Wallpaper/README.md)

## 在 Unity 中预览织物

仓库自带独立的织物预览工具。角色模型和完整演示场景未随仓库提供。

1. 用 **Unity 2021.3.0f1** 打开仓库根目录，选择 **Tools → Silk and Shade → Fabric Preview**。
2. 调整力度（**Strength**）和拉伸角度（**Pull angle (degrees)**），点击 **Next**，对比相同设置下的不同破口。

[接入指南](../../Docs/Integration.md) · [渲染着色器](../../Assets/Shaders) · [织物与飘带模拟](../../Assets/Scripts/Stockings) · [编辑器工具](../../Assets/Editor)

## 许可

原创代码和文档采用 [MIT 许可](../../LICENSE)。角色、美术和音频归各自权利人所有，详见[来源与许可](../../THIRD_PARTY_NOTICES.md)。

## Star 增长趋势

<a href="https://www.star-history.com/#csdjk/LcL-SilkAndShade&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date&amp;theme=dark">
    <img alt="LcL-SilkAndShade 在 GitHub 上的累计 Star 数" src="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date">
  </picture>
</a>
