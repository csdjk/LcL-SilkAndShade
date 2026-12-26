# 将织物交互接到自己的角色

本工程可以在空场景里预览破口、生成织纹。要让角色也能响应拖动，需要先匹配骨架、网格坐标和场景节点。本页列出代码中实际读取的位置，便于替换为你有权使用的模型。

## 只展示模型和待机动画

在主场景的 `ActorStage` 下新建一个独立的空物体，与 `keQing2` 同级。将它放在角色脚底位置，使用唯一的节点名作为 ID，避开已有角色 ID 和路径分隔符。挂上 [ShowcaseActor](../Assets/Scripts/Tools/ShowcaseActor.cs)，把有权使用的模型放在子节点下，保持根节点初始禁用。

将 `height` 设为模型在世界空间中的身高，镜头按这个值取景。可选填显示名、头像和子节点上带动画控制器的 `idleAnimator`。没有动画控制器时不显示暂停按钮。显示名所需字符应包含在界面字体中。

运行时，角色列表会自动添加该节点。此模式只提供观察、光照、环境、截图和可用的待机控制。不要挂载 `StarRailWardrobeActor`，也无需烘焙织物数据。使用 `-executeMethod AtelierViewerSmoke.RunShowcase` 可在编辑器中用临时几何体检查菜单隔离和角色切换，测试不会保存场景。

### 展示页切换

同时包含两个场景的版本在左上角显示两个应用图标。左边进入原神，右边进入鸣潮。鼠标悬停或触屏长按可查看名称，描边标出当前页面。图标来自中国区 App Store 的[原神](https://apps.apple.com/cn/app/id1467190251)和[鸣潮](https://apps.apple.com/cn/app/id6450693428)应用页，作为本地 Sprite 放在 `Assets/Resources/Stockings/WorldIcons`。

本地双场景预览使用 **Tools → Silk and Shade → Build local Tide WebGL**，输出到 `Build/TideWeb`。Pages 使用 **Build Pages showcase WebGL**，输出到 `Build/StockingsWeb`。两种构建的鸣潮角色列表都只开放卡提希娅，在地址后附加 `#Katixiya` 可直接进入。每位角色在当前会话中单独保留款式、光泽、袜口位置、织物损伤、鞋履和待机状态。

两个展示页通过 [ViewerNavigation](../Assets/Scripts/Tools/ViewerNavigation.cs) 共用镜头操作。左键横拖空白处转动角色，右键环绕，中键平移，滚轮以指针位置为中心缩放。点击空白处收起面板，双击空白处归位。鸣潮支持双指捏合缩放和双指同向滑动环绕，点击水面会泛起涟漪。

鸣潮的「场景」可选择星海、极光和晚霞，调整星云、星光、薄雾和倒影。「光照」单独调整角色的光线方向、强度、亮度和边缘光。两个展示页共享「环境」中的音乐、织物音效和微风设置。

### 界面语言

竖屏时，语言入口跟随菜单移到底部。侧栏收起时，点击 **文A** 图标可以打开同一菜单。

点击左侧菜单「环境」下方的 **语言**，可选择简体中文、繁體中文、English、日本語、한국어、Français、Deutsch、Español、Português 或 Русский。葡萄牙语使用巴西常用表达。初次打开时跟随系统语言，未支持的语言使用英语。手动选择后，当前设备通过 Unity PlayerPrefs 的 `SilkAndShade.Language` 记住语言代码。WebGL 加载页使用同名的本地存储项。

[ViewerLanguage](../Assets/Scripts/Stockings/ViewerLanguage.cs) 用简体中文原文查找译文。新增语言时同步扩展语言代码、自称、系统语言映射及每行译文。角色显示名和款式标题保留原值，在显示时翻译。不要修改控件的对象名或存档中的款式名。动态文案在 [语言菜单](../Assets/Scripts/Stockings/WardrobePanel.Language.cs) 的 `ApplyLanguage` 或 `languageChanged` 回调里更新。

本地工程的 `Assets/Resources/Stockings/KeqingUI.ttf` 是字体子集，新增文案要检查字形覆盖。网页模板的 `creator-links.js` 接收 Unity 传来的译文，启动提示及触屏指引使用模板中的 `webCopy`。验证时检查窄屏菜单、打开面板后切换语言、刷新保留选择，以及网页操作指南。

### WebGL 预览与构建

在 **Tools → Silk and Shade** 选择 **Build local showcase WebGL**，输出到 `Build/ShowcaseWeb`。公开试玩选择 **Build Pages showcase WebGL**，输出到 `Build/StockingsWeb`，随后按试玩页发布流程封装。两个入口都不改写 `Main.unity`。

本地预览使用 [18478](http://127.0.0.1:18478/)。已有服务指向 `Build/ShowcaseWeb` 时，更新该目录并刷新原页面。服务未启动时，在工程根目录运行 `python -m http.server 18478 --bind 127.0.0.1 --directory Build/ShowcaseWeb`。端口被占用时先核对服务归属，不另开端口。

### 原装鞋与光脚

在衣橱中选择「光脚」或「原装」，也可以轻点鞋或脚来切换。拖动时仍然旋转角色。八重神子在光脚模式下使用单独重建的双腿。刻晴、雷电将军、芙宁娜、镜流和黄泉共用从八重神子原装模型提取的前掌，各自适配脚踝、脚长、朝向和站立高度。

本地准备好 `Assets/AssetsRaw/YaeMiko/YaeMiko.fbx` 和同目录的 `Textures/Body_Diffuse.png` 后，选择 **Tools → Silk and Shade → Bake local Yae forefeet**。烘焙完整八重神子时也会执行这一步。[提取工具](../Assets/Editor/YaeForefootBake.cs) 会保留两侧的脚趾、独立趾甲和原始 UV，在 `Assets/Resources/Stockings/` 生成两份前掌网格和一张局部贴图。这些资源仅保留在本地。缺少资源时，依赖前掌贴图的五个角色会隐藏切换入口。

八重神子切换到「光脚」时会提跟浮空，暂停待机可以定格动作，切回「原装」恢复腿型和站立高度。WebGL 启动时可用 [八重神子光脚预览](http://127.0.0.1:18478/#YaeMiko/barefoot) 直接进入该状态。省略 `/barefoot` 时保持原装。详见[八重神子浮空姿态](八重神子浮空姿态.md)。

更换模型后，用 `-executeMethod FootwearSmoke.Run` 在播放模式检查贴图坐标、脚部接缝、穿脱还原和角色切换。该检查自行退出 Unity，启动时省略 `-quit`。在 `Logs/footwear-*.png` 复查脚背过渡、鞋饰残留和脚底接地情况。附加 `-yaeFootStudy` 可导出八重神子的蒙皮结果 `Logs/YaeLegStudy.bin`，并拍摄同一姿势的日景、夜景和皮肤散射开关对照。附加 `-yaeHoverPreview` 可按每秒 30 帧录制 6 秒动作，输出到 `Logs/footwear-hover-000.png` 至 `179.png`。

### 雷电将军本地接入

本地角色 ID 为 `Raiden`。在 `Assets/AssetsRaw/Raiden/` 下保留 `Raiden.fbx`、`MaterialParams.json` 和 `Textures/`。替换模型或贴图后，选择 **Tools → Silk and Shade → Bake local Raiden Shogun**。烘焙成功后再将预制体登记到角色目录，无需修改主场景。模型、材质、头像和界面字库留在本地。

[烘焙工具](../Assets/Editor/YaeMikoBake.cs) 与八重神子共用骨架和材质处理流程。雷电将军原装长袜与鞋子共用材质编号，脚踝两侧的 UV 分区也不同。替换网格时需要复查脚踝处的连通三角形，确保换装仍保留鞋底、绑带和脚饰。原始服装使用模型自带的纹样。

用 `-executeMethod YaeMikoViewerSmoke.RunRaiden` 在播放模式检查角色切换、材质、拖动与回弹。该检查自行退出 Unity，启动时省略 `-quit`。头像取自 `Logs/silk-raiden-icon.png`，确认构图后放入角色目录下的 `Resources/StarRail/Portraits/Raiden.png`。界面字库需包含「雷电将军」。重新构建本地 WebGL 后，在顶部角色栏选择雷电将军。

### 芙宁娜本地接入

在 `Assets/AssetsRaw/Furina/` 保留 `Furina.fbx`、`MaterialParams.json`、`Textures/`、`Avatar_Tex_Face_Shadow.png` 和 `Avatar_Tex_Specular_Ramp.png`。长发还需要 `Materials/Avatar_Girl_Sword_Furina_Mat_Effect.json` 以及根目录下的 `Avatar_Girl_Sword_Furina_Tex_EffectHair_Diffuse.png` 与 `Avatar_Girl_Sword_Furina_Tex_EffectHair_Lightmap.png`。选择 **Tools → Silk and Shade → Bake local Furina** 生成角色。头像使用 `Resources/StarRail/Portraits/Furina.png`，字体子集需包含「芙宁娜」「短发」「长发」。

`TuneFurina` 在烘焙时设置描边、脸部阴影、布料补光与金属高光。金属渐变图为 256 × 2，按长边横向采样。调整外套时注意 `Hair` 图集的第三个材质分区也包含虹膜。预览时分别检查蓝装的暗部褶皱、白装领花和袖口、长发背光面，以及转动视角时帽饰的反光。

「蓝装」配短发，「白装」配长发。选好服装后仍能单独切换发型。字体子集还需包含「蓝装」「白装」。本地素材只有一套基础配色，烘焙时从现有的 `Body_Diffuse` 和 `Hair_Diffuse` 生成白装材质，共用原模型、骨架和光照贴图。布料区域按当前 1024 × 1024 图集定位，更换图集布局时需同步调整 `WhiteFabric`。长发网格有独立的骨骼索引，短发状态下停止绘制、模拟和拾取这两条发束。

用 `-executeMethod YaeMikoViewerSmoke.BakeFurinaAndRun` 烘焙并测试蓝白装切换、长发拖拽、风力与雨滴设置。该检查自行退出 Unity，启动时省略 `-quit`。构建后在本地 WebGL 地址后加 `#Furina` 可直接打开角色。

## 先分别检查形状和材质

从 **Tools → Silk and Shade → Fabric Preview** 打开独立预览。这个窗口用 [TearProfile](../Assets/Scripts/Stockings/TearProfile.cs) 生成破口的上、下端点及每一行的左右边界，与运行时共用轮廓算法。它显示的是已经撕开后的形状，力度调到 0 仍有最小开口。演示中是否触发撕裂由交互逻辑另外判断。

预览对比中，力度为 0.72，拉力方向为 25°，只改变随机种子。网格间隔为 10 mm。

| Seed 42 | Seed 43 |
| :---: | :---: |
| <img src="Fabric-42.png" width="290" alt="种子 42 的织物破口，上端向右偏移"> | <img src="Fabric-43.png" width="290" alt="种子 43 的织物破口，右侧开口较宽"> |

通过 **Tools → Stockings → Create wardrobe presets** 生成 17 款预设，其中 6 款为过膝款。[预设定义](../Assets/Scripts/Stockings/HosieryCollection.cs)中列出了各项参数。在 Project 窗口中打开 `Assets/Resources/Stockings/Wardrobe.asset`，可查看染色、光泽、粗糙度、弹性和破口大小。要长期保留自定义样式，请同时调整 [WardrobeBake.cs](../Assets/Editor/WardrobeBake.cs) 中的生成逻辑，或在重新生成前备份自己的预设。未提供的 `Look0.png` 到 `Look16.png` 只影响角色缩略图。

## 接入网格和输入

1. **建立角色映射。** [CameraController](../Assets/Scripts/Tools/CameraController.cs) 从 `rotateObject` 下寻找 `keQing2`。替换为你的角色节点，并核对 [StockingSurface](../Assets/Scripts/Stockings/StockingSurface.cs) 读取的 `body`、`hair`、`face`、`Lining` 子节点。手臂、腿部和飘带还使用了具体骨骼名。若只研究破口生成，可以跳过整套角色接入。
2. **校准坐标。** [StockingBake](../Assets/Editor/StockingBake.cs) 中的 `Rig` 路径、`LegCoordinates` 的高度阈值、[StockingDamage](../Assets/Scripts/Stockings/StockingDamage.cs) 的 `Radial` 和 [GarmentBake](../Assets/Editor/GarmentBake.cs) 中的区域划分均按样例网格编写。先按自己的绑定姿态、模型单位和局部轴调整，再生成交互数据。只改文件名无法完成适配。
3. **烘焙表面。** 先在模型副本上操作。烘焙会写入预制体和网格。原入口要求 `Assets/AssetsRaw/KeQin/Idle/body.asset` 和同目录的 `Keqing.prefab`，缺失时菜单禁用。适配后运行 **Tools → Stockings → Bake interaction data**。身体网格的第 3 套 UV（通道索引 2）保存绑定坐标，`Surface.bytes` 保存与顶点顺序关联的 SRF3 数据。网格细分、拓扑或绑定发生变化时重新烘焙。
4. **对齐 CPU 和 GPU。** [HosieryCollection.cs](../Assets/Scripts/Stockings/HosieryCollection.cs) 的 `MaterialHeight` 与 `WornHeight` 在材料坐标和穿着坐标之间转换。连同 `HemRelief` 一起修改时，请同步 [Stocking.hlsl](../Assets/Shaders/Libs/Stocking.hlsl) 的对应公式。先测试静止，再下拉边缘并松开，最后检查破口是否沿着同一片织物移动。
5. **接入界面。** 角色演示的 [WardrobePanel](../Assets/Scripts/Stockings/WardrobePanel.cs) 需要 `Canvas/Panel`、字体、图标和手势素材。可将其替换为自己的 UI。独立预览窗口只使用 Unity 编辑器的内置控件。

## WebGL 角色按需加载

两个 showcase 构建入口都会读取 `Resources/StarRail/Catalog.json`。首屏只包含默认角色和头像。目录中的其他角色和可选展示角色各自打成一个 WebGL AssetBundle，首次点击或通过展示角色的 URL 片段直达时加载。切回时复用本次会话的预制体或展示实例。下载失败后仍可操作当前角色，再次点击目标头像可重试。

[构建脚本](../Assets/Editor/ViewerActorBundles.cs) 在打包期间将目录中的预制体临时移出 `Resources`，结束时移回。构建时请勿同时编辑这些预制体。若编辑器被强制退出，检查原目录缺失的预制体，并按 GUID 恢复对应资源后再构建。

本地原始构建需要保留 `Build/*.bundle`。静态站点按 `viewer-actors` 清单封装，每个角色和主场景共用无损分块格式。[加载器](../Tools/pages-runtime.js) 接收角色 ID 到分块清单的映射。首屏必需资源到齐后，按目录顺序一次预取一块到 Cache Storage。点选时复用进行中的同一块，并行下载缺失块。切换到其他目标时暂停无关预取。

页面隐藏、缓存不可用，或浏览器报告省流、蜂窝网络、2G 或 3G 时不主动预取其他角色。浏览器无法识别网络类型时仍可能产生额外流量。验收时分别测量进页立即切换、预取后切换、切回已加载角色，并检查跨角色抢占和断网重试。

静态站点的首屏场景由桌面和移动端共用。[贴图拆分脚本](../Tools/mobile_assets.py) 核对 WebGL 构建实际使用的半分辨率设置，省去 GPU 不会使用的最高 mip 层，并将已处理贴图标记为不再受此限制。主贴图首屏保留 Unity 生成的 512 及以下各级，达到原手机端显示分辨率。桌面首帧后补齐原始 1024 层。切到其他角色后暂停请求下一张贴图。网络失败时继续显示已加载的清晰度，并将失败的贴图标识写入控制台。原始 Unity 构建不拆分贴图。更新加载器时需同步重新构建和封装，保留页面中的 `viewer-mips` 版本标记。

### WebGL 首屏传输

封装版将程序压缩为 `.wasm.gz.bin`，在浏览器解压的同时编译。静态服务器按二进制文件提供原始内容，不要为已封装的文件手动标记 `Content-Encoding: gzip`。程序原始字节的哈希仍用于标识版本。

桌面和手机共用一份首屏场景清单，桌面端另有贴图细节清单。封装时通过 [filter_web_chunks](../Tools/load_filter.py) 在 UnityFS 块之间切分，记录每段在原始数据中的位置。浏览器逐段校验、解压并还原首屏场景，交给 Unity 后等待首帧。发布时将入口页、加载器和本次封装生成的全部文件一起更新。

## 渲染和构建差异

- 公开版通过 Package Manager 使用标准 URP 12.1.6。在自己的场景中创建并指定 URP 管线和 Renderer，按需要添加 [角色 Renderer Feature](../Assets/Scripts/Render/miHoYoFeature.cs)。若使用旧版光照面板，请为 `UIEvents.outlineRenderer` 赋值，并确保目标 Feature 名为 `Outline`。
- [CharacterLight](../Assets/Scripts/Render/CharacterLight.cs) 使用标准 Bloom，将曝光系数折算到强度中。在线演示使用定制的后处理，画面可能有所差异。使用标准 URP 时请保持默认设置，只有同时提供独立 Bloom 曝光参数和渲染器列表的定制管线才需要定义 `LCL_CUSTOM_URP`。
- [WebGL 桥接](../Assets/Plugins/LcLLoading.jslib) 与 [加载代码](../Tools/pages-runtime.js) 可供集成参考。完整站点模板和部署配置未打包。网页构建入口依赖自己的 `Assets/Scenes/Main.unity`，复用时请同步修改场景路径。
- `Tools/ambience/` 为可选离线音频脚本，部分需要自备录音。Python 工具不会在 Unity 导入时运行。

## 从哪里读代码

| 想了解的效果 | 入口 |
| --- | --- |
| 身体与面部的分区光照、边缘光和描边 | [ToonBody.shader](../Assets/Shaders/ToonBody.shader) · [ToonFace.shader](../Assets/Shaders/ToonFace.shader) |
| 拖动边缘时，如何让纹理和破口随布料滑动 | [StockingHemDrag.cs](../Assets/Scripts/Stockings/StockingHemDrag.cs) · [HosieryCollection.cs](../Assets/Scripts/Stockings/HosieryCollection.cs) · [Stocking.hlsl](../Assets/Shaders/Libs/Stocking.hlsl) |
| 如何根据力度和方向生成破口，让断纱贴合边界 | [TearProfile.cs](../Assets/Scripts/Stockings/TearProfile.cs) · [StockingDamage.cs](../Assets/Scripts/Stockings/StockingDamage.cs) · [TornYarn.cs](../Assets/Scripts/Stockings/TornYarn.cs) |
| 局部网格如何拾取、拉伸和恢复 | [StockingSurface.cs](../Assets/Scripts/Stockings/StockingSurface.cs) · [StockingPatch.cs](../Assets/Scripts/Stockings/StockingPatch.cs) |
| 飘带与裙摆如何跟随骨骼运动 | [RibbonSimulation.cs](../Assets/Scripts/Stockings/RibbonSimulation.cs) · [SkirtSimulation.cs](../Assets/Scripts/Stockings/SkirtSimulation.cs) |
| 如何生成织纹、预设和交互数据 | [WardrobeBake.cs](../Assets/Editor/WardrobeBake.cs) · [StockingBake.cs](../Assets/Editor/StockingBake.cs) |

[返回项目首页](../README.md)
