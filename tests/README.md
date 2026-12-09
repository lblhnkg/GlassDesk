# 测试计划

第一阶段建立三类测试：

- 布局测试：给定容器尺寸和项目数量，验证可见项目、4 项叠放和 9 项叠放选择。
- 状态机测试：Collapsed、Expanded、Resizing、Overflow、Launching、Suspended 的中断和反向转换。
- 性能采样：启动内存、静止 CPU、显示一个容器时的 GPU/内存、展开动画峰值和多屏 DPI 切换。

透明窗口、DWM 合成和桌面 Z-order 必须在 Windows 11 实机上做验收记录，不能只用单元测试替代。

当前可执行测试位于 `GlassDesk.Tests.csproj`，不依赖第三方测试框架，覆盖：

- 收起和展开状态下的网格容量、溢出数量、4/9 叠放选择。
- 设置尺寸边界、叠放偏好规范化、最近目录去重。

运行：`dotnet run --project tests/GlassDesk.Tests.csproj`。
