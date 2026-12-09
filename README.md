# GlassDesk

GlassDesk 是一个只面向 Windows 11 的常驻桌面文件整理工具原型，核心视觉目标是“透底的液态玻璃容器”：玻璃框显示真实桌面壁纸，文件图标位于玻璃容器内部，容器可拖拽调整大小，空间不足时以角落叠放缩略层表示仍有更多项目。

当前交付是可编译的源码第一版，不复制 DeskBox 源码。DeskBox 作为 Windows 文件操作、安全恢复和桌面监听的参考项目，许可证与实现经验记录在 `docs/`。

## 约束

- 目标平台：Windows 11，暂不兼容 Windows 10。
- 常驻运行：托盘驻留，桌面容器按需显示和隐藏。
- 设备目标：无独立显卡、8 GB 内存的轻薄笔记本也应可长期运行。
- 视觉：能看到桌面壁纸背景；容器本身不能表现为灰色卡片或传统不透明毛玻璃。
- 交互：容器可调整大小；展开、收缩和图标布局具有视频中类似的缩放动画。
- 溢出：图标空间不足时显示叠放入口；电脑端支持 4 / 9 项叠放密度，由容器尺寸或用户设置决定。
- 文件语义：真实文件和真实路径优先，视觉布局不能掩盖移动、复制、删除等操作的实际影响。

## 开发环境红线

在形成完整、可退出/卸载、可回滚的构建前，不在用户的 Windows 上启动开发服务器、透明窗口实验或未完成的常驻程序，不修改桌面层级、系统设置、开机启动或用户文件。需要交互实验时使用隔离的 Windows 11 虚拟机或专用测试机。详细记录见 `docs/PROJECT_LOG.md`。

## 当前实现

- 选择一个真实文件夹并读取其直接子项，文件和目录按名称排序；双击项目可交给 Windows 默认程序打开。
- 支持通过右下角手柄调整容器尺寸，并记住所选文件夹和尺寸偏好。
- 根据窗口尺寸计算可见网格与溢出数量；展开/收起有短时 Composition 缩放动画。
- 当前 UI 是功能骨架：透明壁纸合成、桌面层驻留、真实图标/缩略图、4/9 项叠放视觉和动态壁纸均未验收，不能作为视觉完成版或安装包使用。

## 当前目录

- `docs/PROJECT_LOG.md`：持续记录构想、决策、踩坑和下一步。
- `docs/TECH_STACK_RESEARCH.md`：Windows 11 技术路线调研和取舍。
- `docs/PRODUCT_CONCEPT.md`：液态玻璃容器的产品模型和交互定义。
- `docs/TECH_STACK_RESEARCH.md` 还记录了用户视频的本地关键帧观察，以及 `lblhnkg/DeskBox` fork 的源码/许可证研究。
- `src/GlassDesk/`：WinUI 3 / Windows App SDK 源码第一版。
- `tests/`：行为和性能回归测试位置。
- `docs/USER_GUIDE.md`：随发布版提供的使用引导。

## 阶段计划

1. 技术验证：在隔离 Windows 11 测试环境验证透明桌面窗口、输入命中、壁纸透底、DPI 和多屏。
2. 视觉原型：实现一个玻璃容器、拖拽缩放、展开/收缩动画和 4/9 项叠放。
3. 文件原型：映射一个真实目录，显示图标并实现安全的打开、拖入、拖出。
4. 常驻优化：测量 CPU、GPU、内存和窗口句柄，加入空闲降频和可见性策略。
5. 扩展能力：规则整理、撤销日志、更多容器和多屏布局记忆。

源码构建：`dotnet restore src/GlassDesk/GlassDesk.csproj --configfile NuGet.Config`，然后 `dotnet build src/GlassDesk/GlassDesk.csproj --no-restore -p:Platform=x64`。构建不会启动应用。


## 测试版下载



## Beta Download

- Windows 11 x64 package: https://github.com/lblhnkg/GlassDesk/releases/download/v0.1.0-beta/GlassDesk-win-x64-v010beta.zip
- Source archive: https://github.com/lblhnkg/GlassDesk/releases/download/v0.1.0-beta/GlassDesk-source.zip
- Tester feedback: https://github.com/lblhnkg/GlassDesk/issues/1

SHA-256: F885BEF02691F9FD7002910B91A8F5AE2B4D9C90D8ADF6B6DA875B7F350A721E
