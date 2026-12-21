# LcL-SilkAndShade · 丝与影

丝与影是一个用 Unity URP 制作的风格化角色渲染与实时织物交互演示。打开网页版，点击顶部头像就能在刻晴、八重神子、雷电将军、芙宁娜、黄泉和镜流之间切换。

**[在线试玩](https://csdjk.github.io/LcLGenshinImpact/viewer/)**　·　**[直接体验芙宁娜](https://csdjk.github.io/LcLGenshinImpact/viewer/#Furina)**　·　[下载录屏（25.8 秒，7.98 MiB）](https://raw.githubusercontent.com/csdjk/LcL-SilkAndShade/main/Docs/Demo/demo.mp4)　·　[接入指南](Docs/Integration.md)

## 在线试玩

- **换装与发型**　芙宁娜的蓝装默认搭配短发，白装默认搭配长发。换装后可以单独切换发型，拖动空白处转到背面，就能看清两束长发的摆动。
- **雨滴与水痕**　打开「雨滴」开关，点击旁边的「雨滴」文字，调节雨滴密度、大小、流动速度、水痕长度、湿润程度和高光强度。
- **织物拉伸**　拖动袜口，观察花纹和破口如何随布料滑动、堆叠。试着从不同方向拉伸面料，力度和方向都会影响破口形状。
- **发丝与饰品**　拖动八重神子的发梢、衣摆或耳坠，松手观察回弹。

点击「文A」可切换十种界面语言。下次用同一浏览器打开时，会沿用上次的选择。

## Windows 交互壁纸

**[下载 Windows 交互壁纸（x64）](https://github.com/csdjk/LcL-SilkAndShade/releases/latest)**　·　[操作说明](Tools/Wallpaper/README.md)

在桌面空白处移动鼠标，角色会转头看向指针。按住 `Ctrl`，拖动角色可旋转，滚动滚轮可缩放。双击托盘图标或按 `Ctrl + Alt + W` 切换角色和调整画面。退出程序即可恢复原桌面。

https://github.com/user-attachments/assets/b28c2343-26a4-40f8-928a-6ecaea6086d0

## 织物交互预览

<p>
  <img src="Docs/Demo/overview.jpg" width="49%" alt="角色全身与衣橱界面">
  <img src="Docs/Demo/presets.jpg" width="49%" alt="在 17 款预设中切换到网纹材质">
  <img src="Docs/Demo/stretch.jpg" width="49%" alt="局部拉伸与不规则破口">
  <img src="Docs/Demo/fold.jpg" width="49%" alt="下拉双条纹袜口时的布料堆叠">
</p>

## 在 Unity 中预览

用 **Unity 2021.3.0f1** 打开仓库根目录，选择 **Tools → Silk and Shade → Fabric Preview**。调节力度和角度，点击 **Next** 对比不同的破口。无需角色模型或场景。

[渲染着色器](Assets/Shaders) · [织物与飘带模拟](Assets/Scripts/Stockings) · [编辑器工具](Assets/Editor)

原创代码和文档采用 [MIT 许可](LICENSE)。演示中的角色、美术和音频归各自权利人所有，仓库不含角色模型和完整场景。详见[来源与许可](THIRD_PARTY_NOTICES.md)。

## Star 增长趋势

<a href="https://www.star-history.com/#csdjk/LcL-SilkAndShade&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date&amp;theme=dark">
    <img alt="LcL-SilkAndShade 在 GitHub 上的累计 Star 数随时间的变化" src="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date">
  </picture>
</a>
