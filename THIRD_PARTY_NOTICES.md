# 来源与许可

[MIT 许可](LICENSE) 适用于本项目作者有权授权的原创代码和文档。下列依赖和资料保留各自的许可。

## Unity 与工具

- [Packages/manifest.json](Packages/manifest.json) 和 [Packages/packages-lock.json](Packages/packages-lock.json) 记录 Unity Package Manager 依赖。Unity 编辑器、URP、Input System、TextMesh Pro、UGUI 和 Mathematics 由用户的 Unity 环境安装，使用时请查阅对应包中的许可文件。
- [Tools/mobile_assets.py](Tools/mobile_assets.py) 和 [Tools/load_filter.py](Tools/load_filter.py) 分别依赖 UnityPy 和 lz4。音频脚本使用 NumPy、SciPy、soundfile 等依赖。它们均为可选工具，执行织物预览不需要安装 Python 依赖。

## 数据与参考实现

- [subtle.csv](Tools/keqing-idle/subtle.csv) 和 [listening.csv](Tools/keqing-idle/listening.csv) 取自 Mesh2Motion 的 CC0 人形动画 [idle-subtle](https://github.com/Mesh2Motion/mesh2motion-app/blob/342da14956893dab0d2a4687588c2ce09f423e01/static/assets/human/animations/idle-subtle.glb) 和 [idle-listening](https://github.com/Mesh2Motion/mesh2motion-app/blob/342da14956893dab0d2a4687588c2ce09f423e01/static/assets/human/animations/idle-listening.glb)。每份表包含 64 个采样，保留双臂与手腕相对首帧的旋转变化，已去均值并做循环平滑。
- [Node.hlsl](Assets/Shaders/Libs/Node.hlsl) 中的辅助函数来自作者维护的 [LearnUnityShader](https://github.com/csdjk/LearnUnityShader)，仅保留当前项目使用的五个函数。
- [music.py](Tools/ambience/music.py) 执行时会下载 [VSCO 2 Community Edition](https://github.com/sgossner/VSCO-2-CE/tree/440300901dfe9275fd84e0b7763af1f8443ae62e) 的 CC0 采样，仓库未打包音源。

## 在线演示

在线演示用于展示技术效果。演示中的《原神》《崩坏：星穹铁道》角色、名称与相关素材归各自权利人所有。仓库不提供角色原始模型、贴图、动画文件、录音、角色网格数据或成品资源的再分发许可。请使用自己有权使用的素材进行集成。
