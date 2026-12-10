# LcL-SilkAndShade · 丝与影

**Unity URP 风格化角色渲染与实时织物交互**

Toon shading and interactive fabric deformation in Unity.

[在线试玩 · 刻晴的衣橱](https://csdjk.github.io/LcLGenshinImpact/viewer/) · [接入说明](Docs/Integration.md) · [MIT 许可](LICENSE)

拖动织物的边缘，花纹和破口会随布料一起移动。拉伸织物时，施力方向、力度和随机种子共同决定破口形状。这里公开了这些交互的 C# 和 HLSL 实现，以及角色光照、飘带模拟和编辑器烘焙工具。

**想看完整角色效果，可以直接[在线试玩](https://csdjk.github.io/LcLGenshinImpact/viewer/)。** 源码工程提供不依赖角色的织物预览和预设生成工具，未附带演示角色、原始贴图或完整场景。

## 在 Unity 中试一试

1. 克隆仓库，用 Unity Hub 打开仓库根目录。验证环境为 **Unity 2021.3.0f1** 和 **URP 12.1.6**，首次打开请等待 Package Manager 安装依赖。
2. 选择 **Tools → Silk and Shade → Fabric Preview**。无需打开场景或进入播放模式。
3. 调节 **Strength** 和 **Pull angle**。点击 **Next** 换一个随机种子，打开 **Snap to net strands** 可观察网眼织物的边界变化。

下图来自同一次 Unity 验证。力度为 0.72，拉力方向为 25°，只改变随机种子。网格间隔为 10 mm。

| Seed 42 | Seed 43 |
| :---: | :---: |
| <img src="Docs/Fabric-42.png" width="290" alt="种子 42 的织物破口，上端向右偏移"> | <img src="Docs/Fabric-43.png" width="290" alt="种子 43 的织物破口，右侧开口较宽"> |

要查看材质参数，选择 **Tools → Stockings → Create wardrobe presets**。该命令会在 `Assets/Resources/Stockings/` 下生成织纹贴图和 `Wardrobe.asset`，包含 **17 款预设，其中 6 款为过膝款**。再次运行会覆盖生成的预设，手动调参前请先复制一份。

## 从哪里读代码

| 想了解的效果 | 入口 |
| --- | --- |
| 身体与面部的分区光照、边缘光和描边 | [ToonBody.shader](Assets/Shaders/ToonBody.shader) · [ToonFace.shader](Assets/Shaders/ToonFace.shader) |
| 拖动边缘时，如何让纹理和破口随布料滑动 | [StockingHemDrag.cs](Assets/Scripts/Stockings/StockingHemDrag.cs) · [HosieryCollection.cs](Assets/Scripts/Stockings/HosieryCollection.cs) · [Stocking.hlsl](Assets/Shaders/Libs/Stocking.hlsl) |
| 如何根据力度和方向生成破口，让断纱贴合边界 | [TearProfile.cs](Assets/Scripts/Stockings/TearProfile.cs) · [StockingDamage.cs](Assets/Scripts/Stockings/StockingDamage.cs) · [TornYarn.cs](Assets/Scripts/Stockings/TornYarn.cs) |
| 局部网格如何拾取、拉伸和恢复 | [StockingSurface.cs](Assets/Scripts/Stockings/StockingSurface.cs) · [StockingPatch.cs](Assets/Scripts/Stockings/StockingPatch.cs) |
| 飘带与裙摆如何跟随骨骼运动 | [RibbonSimulation.cs](Assets/Scripts/Stockings/RibbonSimulation.cs) · [SkirtSimulation.cs](Assets/Scripts/Stockings/SkirtSimulation.cs) |
| 如何生成织纹、预设和交互数据 | [WardrobeBake.cs](Assets/Editor/WardrobeBake.cs) · [StockingBake.cs](Assets/Editor/StockingBake.cs) |

## 使用范围

原创代码和文档按 [MIT License](LICENSE) 开源。第三方依赖、采样和参考资料见 [来源与许可](THIRD_PARTY_NOTICES.md)。在线演示中的角色、商标、美术和音频不在本仓库的 MIT 授权范围内。

本项目由个人开发，与演示角色的权利方无官方关联。
