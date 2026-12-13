# M5 收尾与结项检查（2026-12-13）

M0–M4 的出口条件在 2026-11-21 已全部达成；这一轮补 M1/M4 明确留到后面、
但最终没有落地的两项，以及设计 §11.2 里高倍率下的矢量网格线；结项时
明确放弃两个设计提案。

## 功能门槛

| 项 | 判据 | 结果 |
|---|---|---|
| 图案库补全 | block / beehive / blinker / glider / r_pentomino / lwss / pulsar / gosper_gun 共 8 个 | ✅ |
| 图案行为验收 | 静物不动；脉冲星周期 3；LWSS 4 代平移 2 格；枪每 30 代多一个 5 格滑翔机 | ✅ `test_patterns.cpp` 3 条新测试 |
| 图案来源可追溯 | 枪 / 脉冲星 / LWSS 取自 Golly / LifeWiki 公开 RLE，文件头保留 `#N/#O/#C` | ✅ 见下 |
| 图案数量一致性 | 托管侧手算每个图案的活细胞数，解码结果逐项相等 | ✅ `Known_patterns_keep_their_canonical_population` |
| 内嵌回退 | 没有 `data/patterns` 时用的内嵌 RLE 与已验证文件逐格一致 | ✅ `Embedded_fallback_matches_the_verified_patterns` |
| 网格线开关 | 工具栏“网格”按钮与 `G` 键都能切换；按钮文案跟随状态 | ✅ 截图 `m5-grid-on/off/shortcut.png` |
| 网格线阈值 | 低于 6× 不画；≥6× 时画在格子边界上，包含外边缘 | ✅ `GridLinesTests` 18 条 |
| 网格线裁剪 | 平移出画布或棋盘外的线不画；网格完全在屏外（含左上方向）时一条都不画 | ✅ `GridLinesTests` |
| 设备像素对齐 | 100% / 125% / 150% 下都是 1 设备像素宽，半像素边界不被取整错位 | ✅ `SnapToDevicePixel` 测试 |
| 大棋盘不扫全表 | 线数由画布和阈值决定，不随世界尺寸增长 | ✅ `Huge_grids_cost_lines_per_visible_cell_not_per_world_cell` |
| 高倍率矢量网格线 | 网格线是独立 `DrawingContext` 矢量层，不烘进一格一像素的位图 | ✅ `GridOverlay` + 截图 |
| 工具栏不裁切 | 默认 1200 px 下 `.cew` 打开/保存按钮可见；窄窗口换行而不是裁掉 | ✅ 截图 + 布局检查 |
| 测试规模 | 原生 105 例 / 托管 163 例全绿 | ✅ `scripts/test.sh` |

## 图案来源

| 图案 | 来源 | 验收 |
|---|---|---|
| `gosper_gun.rle` | `p-ranav/cgol` 的 Golly 样例 `samples/gosperglidergun.rle` | 36 格；第 30/60/90 代分别 41/46/51 格，原 36 格仍在 |
| `pulsar.rle` | `Pamblam/Go-Life` 的 `patterns/rle/pulsar.rle`（LifeWiki RLE 镜像） | 48 格；第 3 代回到初态 |
| `lwss.rle` | 同上 `patterns/rle/lwss.rle` | 9 格；4 代平移 2 格，20 代平移 10 格 |

原始文件：
`https://github.com/p-ranav/cgol/blob/master/samples/gosperglidergun.rle`、
`https://github.com/Pamblam/Go-Life/blob/master/patterns/rle/pulsar.rle`、
`https://github.com/Pamblam/Go-Life/blob/master/patterns/rle/lwss.rle`。

M1 的教训仍然有效：手抄的枪 38 格、脉冲星周期不对、LWSS 不平移——所以这次三份文件
都带出处注释，并由行为测试而不是"看起来像"来验收。

## 实现说明

- **网格线为什么放在 C# 的矢量层**：画布位图是一格一像素，再由 `Image` 拉伸到
  `Viewport.DestinationRect`。如果把线画进位图，一条 1 px 线会被放大成整格宽；
  放在上层用 `DrawingContext` 画，缩放时仍然是一设备像素，并且和 `ScreenToCell`
  共用同一个 `Viewport`，线不会和笔刷落点错位。
- **为什么没把整格填充也改成矢量**：热力层的颜色映射（能量归一化、年龄饱和、
  resource 阈值）是 native 的唯一真相；在 C# 重画一遍会制造第二套颜色逻辑。
  这一轮只把"格子边界"这个纯几何问题搬到矢量层。
- **工具栏换行**：原来的横向 `StackPanel` 在 1200 px 默认宽度下已经装不下全部按钮，
  新增“网格”按钮后“打开 .cew”被完全挤出窗口。改成 `WrapPanel`（`ItemSpacing` /
  `LineSpacing`），并把四个文件按钮包成一个 `StackPanel` 组；窄窗口下整组换到
  第二行，而不是拆开或把按钮裁掉。默认宽度下所有按钮可见。
- **设备像素与叠加**：规则坐标先按 `TopLevel.RenderScaling` 对齐到设备像素中心，
  笔宽取 `1 / scaling`，所以 125%/150% 下仍是 1 设备像素；所有线段画在同一个
  `PushOpacity` 层里，交点不会被 alpha 混合两次。
- **开销**：每次重绘只画屏内可见的线，竖线约 `画布宽/格宽` 条、横线约
  `画布高/格高` 条，合计约 `画布宽/格宽 + 画布高/格高`；按 6 px 阈值和
  1200 px 画布算，上限约 400 条线。native 管线一行未改，`scripts/bench.sh`
  复测 1024² 0.693 ms/代、2048² 3.035 ms/代，与 M4 基线（0.683 / 2.970）
  在同一噪声范围内。

## 截图

- `docs/images/m5-grid-on.png`：约 17.4× 缩放，网格开，工具栏显示“网格：开”。
- `docs/images/m5-grid-off.png`：同一视角，网格关，工具栏显示“网格：关”。
- `docs/images/m5-grid-shortcut.png`：用 `G` 快捷键切到关。

## 验证备注

- 一次全量托管测试在并行跑多个构建/测试时，
  `ConcurrencyTests.Hammering_worlds_from_many_threads_survives` 让 testhost 挂起；
  停止并行任务后单独跑与全量重跑都是 3 秒全绿。与 M3 记录的那次偶发同类，未再复现；
  没有证据指向本 diff（这轮没有改 native 引擎、时钟或并发路径，只动了测试与 UI 渲染层）。

## 结项决定

以下两项是设计文档里提到过、但结项时明确不做的：

1. **全矢量逐格填充：不做。** 当前“native 位图填充 + C# 矢量网格线”已满足
   高倍率可读性；把热力颜色映射在 C# 重写会制造第二套真相，收益不抵成本。
2. **生态预设参数：不做。** M2 出口已由默认参数、7/101/999 三种子和 2000 代
   共存测试覆盖；预设属于演示便利项，不是功能缺口。
3. M1 检查单里的目视项按历史记录保留；这轮新增的 UI 只用截图和模型测试钉住，
   没有做 UI 自动化。

至此 M0–M5 全部收口，项目完结。
