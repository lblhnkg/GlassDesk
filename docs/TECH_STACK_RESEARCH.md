# Windows 11 技术路线调研

## 推荐路线

第一阶段采用 **C# + WinUI 3 + Windows App SDK + Windows Composition**。

理由：

- WinUI 3 适合 Windows 11 原生桌面应用，支持现代控件、DPI、主题和可访问性。
- Windows App SDK 提供窗口、生命周期和系统集成能力，同时可以直接取得 HWND 做桌面窗口行为控制。
- Windows Composition 适合做一次性展开、收缩、缩放和淡入动画，动画由合成线程执行，UI 线程不需要逐帧改布局。
- C# 足以承担第一版文件模型、规则、布局和持久化，便于快速验证产品手感。

## 用户设备红线与当前阶段

- 禁止把用户的 Windows 当作半成品实验环境。当前阶段只做文档、源码和离线设计研究；不在该设备上启动开发服务器、运行透明窗口原型、安装图形/视频解码依赖、修改桌面层级或系统设置，也不把未完成程序部署到开机启动。
- 只有形成可交付、可退出/卸载、可回滚的构建后，才讨论由用户选择如何验收。开发期间的交互实验应在隔离的 Windows 11 虚拟机或专用测试机进行。
- 用户提供的 MP4 路径已确认存在，但本轮没有可用的本地解码/逐帧工具；不得声称已看过视频或据此确认具体帧、曲线和视觉细节。Liquid Glass 描述来自 Apple 官方文档与用户文字描述，不是视频逐帧分析。

## 窗口与桌面层

需要研究并实测以下能力组合：

- `Window` / `AppWindow`：创建无边框、可调整大小的桌面容器。
- HWND 样式和 DWM：去除标准标题栏，设置圆角、阴影、非客户区和窗口层级。
- `SetWindowPos` / Z-order：保持容器贴近桌面，同时避免覆盖任务栏和普通应用窗口的操作体验。
- Pointer / manipulation 事件：实现拖动和右下角调整大小。
- 多显示器和 DPI API：以每个显示器的工作区和缩放比例保存容器布局。

## 材质和“透底”路线

### 路线 A：Windows 系统背景材质

WinUI 3 / Windows App SDK 的系统背景材质可以提供 Windows 11 风格的合成背景，但 Mica 和 Acrylic 通常带有系统定义的着色、模糊或噪声。它们适合做系统风格基线，不一定满足视频中“清晰看到桌面壁纸”的要求。

### 路线 B：DWM / Composition 透明窗口（首要验证方向）

以无边框 WinUI 3 窗口作为宿主，通过 DWM / Windows Composition 承载透明视觉层和一次性动画，目标是让桌面壁纸作为真实窗口底层可见。官方文档确认 WinUI 3 `Window` 可与 `AppWindow` / HWND 互操作，也提供窗口尺寸、位置、Presenter 和 Z-order 管理；但这些窗口 API 文档本身不保证任意 WinUI XAML 树都能用 Alpha 透明方式把桌面壁纸显露出来。

所以第一个原型要直接验证 HWND 合成和输入命中，不应先把路线 B 当作已解决。需要测试透明宿主、XAML 内容边缘、圆角、阴影、拖动缩放、多显示器和最小化/隐藏恢复。

### 动态壁纸

动态壁纸要区分应用是否自己采集画面：

- 如果透明窗口确实被合成在动态壁纸之上，壁纸由它自己的宿主持续更新，那么透明区域理论上显示合成器当前提供的底层桌面画面；GlassDesk 不必自行定时抓屏或解码视频。桌面壁纸每次变化仍可能让 DWM/GPU 重合成受影响区域，所以“应用 CPU 空闲”不等于“系统 GPU 完全没有额外成本”。这是有待 Windows 11 实测的推断，不是 WinUI 文档承诺。
- 如果采用从壁纸文件生成的静态采样图，只能反映静态图片/视频壁纸某一帧，不能跟随动态壁纸。周期截图虽然可追帧，但会带来复制/编码/上传开销、额外内存和隐私面；不作为本项目默认或“真透底”实现。
- Windows 没有一个面向任意第三方动态壁纸引擎的通用、受支持的“共享当前壁纸帧”接口可供本项目依赖。针对特定引擎的插件/共享纹理只能作为未来可选集成，不能成为通用路线。
- 若桌面宿主/Z-order 组合无法把容器稳定放在动态壁纸上方、桌面图标交互层下方，需重新评估 Shell 承载路线；不能通过反复截图掩盖这个架构问题。

### 路线 C：壁纸采样底图（保底视觉方案）

如果真正的透明窗口不能稳定达到目标，应用可以读取当前桌面壁纸，按容器屏幕坐标裁剪并作为低频更新的 Composition 视觉底图。更新触发点包括容器移动、尺寸改变、壁纸变化和显示器拓扑变化；静止时不更新。

这条路线能避免持续捕获其他窗口，也比每帧截图更节能。它仍然不是“实时桌面透明”，因此必须在第一阶段用实机确认视觉是否可接受。

### 路线 D：桌面窗口宿主 / DirectComposition

DirectComposition 和更底层的 HWND 合成可以提供更强的透明和动画控制，但实现成本、调试成本和 WinUI 交互边界都更高。只有当路线 A-C 无法满足透底和性能目标时再考虑。

## 动画

- 使用 `Compositor`、`ScalarKeyFrameAnimation`、`Vector3KeyFrameAnimation` 或 WinUI Composition Animation。
- 容器边界变化使用一次性动画；拖拽期间以即时布局为主，避免动画追赶鼠标。
- 图标展开采用少量 stagger，限制同时动画的项目数。
- 应用失去焦点、不可见或用户启用减少动态效果时，直接跳到最终状态。
- 不使用常驻逐帧渲染循环，不使用 WebView Canvas 作为主动画层。

## Apple Liquid Glass 视觉研究与 Windows 映射

Apple 将 Liquid Glass 描述为会响应内容与交互的动态材质，包含透光、折射/反射、高光和对周边内容的视觉处理；它还用于界面控件间的形态融合/转场。SwiftUI 文档通过 `glassEffect`、`GlassEffectContainer`、`glassEffectID` 和 `GlassEffectTransition` 暴露组合与转场能力，并建议将玻璃效果集中管理，避免无节制地叠加材质。

对 GlassDesk 来说，应抽取视觉语言，而不是声称复刻 Apple 私有渲染器：

- 让桌面内容真实可见作为底层；玻璃本体只承载克制的亮边、反射/折射提示、局部色彩偏移和低强度高光，不能铺成灰色或厚重磨砂面。
- 通过少量边缘高光、随光源/指针变化的窄带反射及内容响应的轻微形变，表达材质；具体强度需要基于视频观察和 Windows 视觉迭代确定。
- 展开/收起时让容器轮廓与内容布局连续变形，图标/叠放入口参与同一段转场；采用可中断、短时的 Composition 动画，完成后停止驱动。
- Apple 的折射、模糊和形态融合不能直接由 WinUI `Mica` 替代。Mica 是不透明背景材料，且可能按系统策略退化。Windows 上将由真实透明底层加轻量 Composition/自定义材质尝试近似；与 Apple 原生效果存在平台差异，像素级一致性不作承诺。

Apple 官方参考：

- [Adopting Liquid Glass](https://developer.apple.com/documentation/technologyoverviews/adopting-liquid-glass)
- [Applying Liquid Glass to custom views](https://developer.apple.com/documentation/swiftui/applying-liquid-glass-to-custom-views)
- [Liquid Glass HIG](https://developer.apple.com/design/human-interface-guidelines/materials#Liquid-Glass)

### 用户视频实看记录（2026-12-09）

本机使用工作区内的 `ffmpeg-static` 解码用户提供的 5.32 秒、592×1280、30.08 fps HEVC 视频，抽取关键帧检查；视频文件没有上传到云端。全段画面是 iPhone 主屏幕文件夹的交互：初始为多个圆角半透明小文件夹，每个文件夹内部以少数大图标加 4 个小图标叠放提示更多内容；点开“社交”后，目标文件夹从原网格位置连续放大为几乎全屏的应用网格，底下其余主屏图标淡出/缩小，壁纸在展开态被强烈模糊；随后收回，主屏网格恢复。视频重复播放了展开/收回过程。

据用户补充，壁纸模糊是用户手机的壁纸设置，Windows 版要保留壁纸透底，不复制这个系统模糊。视频能支持的产品观察是“局部文件夹成为连续变形转场的焦点，图标由原位过渡到网格，最终内容区由大小/网格承载，溢出角落用 4 个小图标叠放表达更多文件”。视频本身没有展示玻璃边缘强折射或动态液体高光；视觉目标应从苹果 Liquid Glass 文档补足材质语言，而不能把视频中手机系统的模糊当成玻璃材质。

原视频不可读、解码器在工作区的安装包和抽帧图均已通过 `.gitignore` 排除，避免将媒体工具二进制或用户素材衍生帧纳入项目源码。

## DeskBox fork 源码研究（`lblhnkg/DeskBox`）

检查对象为 GitHub 主分支提交 `e7d35931ea1071b825fd057aed0e5cae6486e6c0`（DeskBox 1.6.2）。这是用户账号的 fork，未把整仓库复制进 GlassDesk，也未运行或构建 DeskBox。

值得借鉴的实现经验：

- **桌面层是专门的 Win32 子系统问题。** `src/DeskBox/Services/WidgetLayerService.cs` 查找并验证 Explorer 的 `SHELLDLL_DefView`，处理桌面 pinned 与动态 Z-order、Show Desktop、前台应用、临时提升、owner 还原和 Z-order 事后校验。该文件本身大量注释和策略分支说明层级行为需要持续修正，不是给窗口加一个 `HWND_BOTTOM` 就能结束。
- **动效需要明确的活动时钟生命周期。** `WidgetCompactAnimationCoordinator.cs` 共享活动动画帧钟，只有注册了动画回调才订阅/保持时钟；最后一个动画结束后释放 clock boost 并清空显示时序缓存；还合并同帧 HWND bounds 更新、跟踪掉帧并在时钟停滞时降级。可借鉴“静止时完全停止”的生命周期思想，不照搬其跨 Win10/11兼容代码或 Native AOT 复杂度。
- **窗口与内容可以分开回收。** `WidgetManager.Memory.cs` 根据可见性、遮挡监视器和隐藏时长暂停被遮挡内容、休眠非活动组内容、回收长时间隐藏的缓存；README 也明确称隐藏设置/Studio 采用 companion process。这是多窗口、大功能桌面套件的优化，GlassDesk 第一版可先采用单进程和单容器，不预先复制进程隔离架构。
- **文件监听需要合并、限额和恢复。** `FolderWatcherService.cs` 用 250 ms debounce、64 条缓冲上限、事件过量时全量 reload、32 KB 原生缓冲、失败退避重连，并把事件派发回 UI 队列。与已有项目防踩坑规则相符。
- **布局持久化要可恢复。** `WidgetLayoutStore.cs` 用独立 schema、备份/损坏隔离、未来 schema 拒绝覆盖、写前后权威交接，避免升级中断后布局丢失。GlassDesk 之后落盘时借鉴其 fail-closed 思路。
- **功能叠放与几何胶囊是两类模式。** 文档和 `WidgetCompactAnimationCoordinator` 体现单个窗口折叠/展开、固定锚点、动态窗口边界与文件栈分组的既有经验。我们的视频主要是应用文件夹的容器几何展开，同时以角落叠层表达内容溢出；应明确区分容器大小调整、容器内图标网格和溢出栈三套状态。

不应误认为已经解决的部分：

- DeskBox README 说明可选 Mica/Acrylic。`WidgetMaterialVisualCalculator.cs` 中的配置是系统材料色调、亮度和透明度；没有证据表明它实现了苹果式折射或任意桌面透明。
- `DesktopWallpaperReadOps.cs` 从注册表或 `TranscodedWallpaper` 读取普通壁纸文件，仅用于 Workshop 玻璃/Acrylic 背景预览。它不是桌面帧捕获器，也不是动态壁纸帧 API。因此它不能为 GlassDesk 的动态壁纸透底背书。
- `WidgetLayerService.cs` 提供复杂的 Explorer owner/Z-order 管理，但它解决的是窗口层级、显示和激活交互，不等于实现了透过 HWND 到动态壁纸的 Alpha 混合。此项仍需独立验证。
- 项目现目标 Windows 11-only，因此不继承 DeskBox 面向 Windows 10 的降级分支。可从 WinUI 3、Windows App SDK、Composition 和桌面 Shell 互操作机制取舍，而非照抄整体架构。

### DeskBox 许可边界

截至该主分支，仓库标明 DeskBox 1.6.0+ 为 `GPL-3.0-only` 加商业双授权。我们可以研究公开源码中的概念和实现方案；若复制、改编或集成其源码并分发衍生软件，必须遵循 GPLv3 对应源代码公开等义务或取得商业授权。DeskBox 的名称、logo、官方模板、官网文案和服务端点有额外保留条款。GlassDesk 当前只记录独立实现思路，不复制源码、品牌资产或官方内容。

## 文件系统

- 第一版使用 `Directory.EnumerateFileSystemEntries` 做按需扫描。
- 目录变化使用 `FileSystemWatcher`，事件去重、250 ms 左右批处理，溢出时全量重新扫描。
- 文件项显示和缩略图加载必须分离，缩略图按可见区域和优先级懒加载。
- 文件移动、复制、删除需要独立的操作服务，后续加入事务日志和恢复。
- 不在 UI 线程执行目录扫描、缩略图读取或文件传输。

## 性能策略

目标是低配设备长时间运行，而不是追求持续动画。

- 目标空闲 CPU 接近 0%，定时器只用于必要的监听和状态维护。
- 仅在容器可见、交互或文件变化时更新 UI。
- 缩略图缓存采用有限容量和弱引用/按需淘汰。
- 静止玻璃背景不重复重绘；移动或调整大小结束后再刷新壁纸采样。
- 大量文件只显示首屏项目，其余使用叠放入口或虚拟化列表。
- 暂不启用 Native AOT、Rust 或 WebView2 作为第一阶段依赖，先用实机指标决定。

### 8 GB 集显设备的预算（尚未实测）

以下是工程预算，用来否决过重的方案，不是当前应用的实测值或保证值。DWM/GPU 指标受驱动、分辨率、缩放、刷新率、壁纸引擎、其他透明窗口和任务管理器采样方式影响很大，GPU 百分比尤其不能脱离机器横向比较。

| 场景 | CPU 增量预算 | GPU 增量预算 | GlassDesk 私有工作集预算 |
| --- | ---: | ---: | ---: |
| 托盘常驻、容器隐藏 | 1 分钟平均 <0.1%，无持续唤醒轮询 | 应接近 0%，不主动提交帧 | 目标 <80 MB |
| 1 个静态透明容器、普通文件图标 | 1 分钟平均 <0.2% | 静止时应接近 0%；若壁纸持续动画，由 DWM 负担的增量待测 | 目标 <120 MB |
| 展开/缩放动画的短时峰值 | 目标 <5% 单核等效，且只持续动画期间 | 目标在常见集显上 <5% 设备利用率，持续时间 <0.5 秒 | 目标不因动画显著增长 |

这些值是验收门槛建议，不是已验证预测。若静态场景不能接近空闲预算，先删减效果/关闭无用刷新，而不是增加 Native AOT 或 Rust；AOT主要影响启动和部署，不会自动减少持续合成成本。必须分别记录进程 CPU 时间、私有工作集、GPU 3D/Copy 引擎利用率、共享 GPU 内存，以及开动态壁纸前后的系统总量。Windows 任务管理器的瞬时百分比不足以单独判定，需要至少 5 分钟稳态采样并对照 DWM/壁纸引擎基线。

经验范围只能作为规划参考：一个极简 WinUI 3/.NET 常驻进程可能落在约 60–150 MB 私有工作集；集成显卡上 GPU 专用显存通常不是主要预算，应用合成表面会计入共享 GPU 内存，可能从数十 MB 起并随容器数量、面积、缩放倍率和缓存增长。当前没有 GlassDesk 可执行构建，不能据此给出实测值；若要求更窄范围，必须在目标级硬件测量。

## 官方资料

- [Manage app windows](https://learn.microsoft.com/en-us/windows/apps/develop/ui/manage-app-windows)：`AppWindow` 用于窗口尺寸、位置、Presenter 和 Z-order；文档也明确窗口尺寸 API 使用物理像素，WinUI 标题栏区域要处理 DPI 缩放。
- [Title bar customization](https://learn.microsoft.com/en-us/windows/apps/develop/title-bar?tabs=winui3)：WinUI 3 可扩展客户区、配置拖动区域，并通过 `AppWindow` 进行窗口互操作。
- [Mica material](https://learn.microsoft.com/en-us/windows/apps/design/style/mica)：Mica 是不透明材质，把壁纸采样融合到材质中；系统为性能会在低端硬件、电池节省模式、透明效果关闭或非活动窗口下退化为纯色背景。它不能满足清晰透底的主视觉要求，但其按需采样思路支持我们避免每帧截屏的性能原则。
- [System backdrops (Mica/Acrylic)](https://learn.microsoft.com/en-us/windows/apps/develop/ui/system-backdrops)：可用于比较系统背景材质及 WinUI 3 实现边界。
- [Composition animations overview](https://learn.microsoft.com/en-us/windows/uwp/composition/composition-animation)：Windows Composition 动画适合把动画交给合成系统，减少 UI 线程逐帧更新。
- [Visual layer](https://learn.microsoft.com/en-us/windows/uwp/composition/visual-layer)：Windows Composition 视觉层与 Win32/WinUI 框架互操作资料入口。
- [Desktop Window Manager](https://learn.microsoft.com/en-us/windows/win32/dwm/dwm-overview)：DWM 负责桌面窗口合成；此文档不是“任意透明 WinUI 窗口可显示动态壁纸”的保证。
- [Layered windows](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features#layered-windows)：Win32 分层窗口透明/混合 API，需验证与 WinUI 3 XAML 输入、渲染的组合兼容性。
- [WinUI 3](https://learn.microsoft.com/en-us/windows/apps/winui/winui3/) 与 [Windows App SDK](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/)：原生桌面 UI 和 Windows App SDK 发布/生命周期资料入口。

## 需要确认的官方能力

- Windows 11 DWM system backdrop 和 WinUI 3 `MicaBackdrop` / `DesktopAcrylicBackdrop` 的实际效果。
- 无边框透明 HWND 的 Composition 和 XAML 内容限制。
- Windows 11 多屏 DPI 切换时，`AppWindow` 边界和指针坐标是否需要重投影。
- 桌面层窗口与资源管理器桌面图标的 Z-order、激活和鼠标命中关系。
- Composition 动画与 WinUI 3 XAML 内容混排时，透明背景、裁剪和命中测试的限制。
- 动态壁纸引擎刷新时，透明桌面层窗口是否能稳定显示最新帧，以及窗口更新引发的 DWM/GPU 增量。

## 技术选型结论

当前先选 WinUI 3 / Windows App SDK。视觉底图采用可替换适配层，先验证系统材质和真实透明，再评估壁纸采样。动画使用 Composition，文件系统使用后台服务和批量监听。所有底层复杂度都以实机性能和视觉验收为进入条件。
