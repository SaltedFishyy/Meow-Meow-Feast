# T024b — 路线图画面（像《同舟共济》，整张图都能看到，点下一站）

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.12。
> "一局 3 站 + 路线图"第 2 步（共 3 步）。T024a 已完成：`MMF.Run.RouteMap`（`Columns`、`Current`、`CanMoveTo`、`MoveTo`、`StationKind`）和数值 `MMF.Data.RunTuning`。**这次只做 b：一个能显示路线图、能点选下一站的画面组件。还不接进游戏流程。**

## 目标
有一个全屏的路线图画面：把一张 `RouteMap` 画出来（列从左到右、站点之间连线），能看出哪个站点是普通 / 难、走过的、当前的、下一步能去的；鼠标点一个能去的站点，画面发出"选了哪个"的事件。

## 相关设计
- `docs/GDD.md` §5.12"路线图"那几条

## 要做的事
1. 新脚本 `Assets/_MMF/Scripts/UI/RouteMapView.cs`（命名空间 `MMF.UI`），只管显示和点选，不管游戏流程：
   - `public void Show(RouteMap map)`：打开画面并按当前状态画出来；`public void Hide()`；`public bool IsOpen`。
   - `public event Action<int> StationChosen`：点了一个**能去的**站点时发出（参数 = 下一列里的站点序号）。**不要在这里调用 `map.MoveTo`**，由以后的流程代码决定（T024c）。点了不能去的点、点空白处：什么都不发生。
   - 发出事件后画面保持打开（由调用方 `Hide()`）。
   - 布局：站点按列从左到右均匀排开，每列内的站点上下均匀排开、整体居中；连线用细长的 `Image`（旋转 + 拉长）画在两站点之间，画在站点下面。
   - 站点外观（颜色是界面排版，放序列化字段，不进数值窗口）：
     - 普通 / 难用不同颜色（例如普通浅色、难红色），站点上写字"普通" / "难"；
     - **当前所在**的站点有明显高亮（例如外框或放大）；
     - **走过的**站点和走过的那条线、以及**已经去不了**的站点和线变暗；
     - **下一步能去**的站点要明显可点（例如亮一点 / 有外框），鼠标移上去再亮一点。
   - 标题文字"选择下一站"，以及"第 X/Y 站"（X = 当前站点所在列 + 1，Y = 总列数）。
   - 场景里**没有 EventSystem**，也不要加。点选自己判断：读 `UnityEngine.InputSystem.Mouse.current` 的左键按下和位置，用 `RectTransformUtility.RectangleContainsScreenPoint` 判断点中哪个站点（Overlay 画布，相机传 `null`）。参考 `BackpackBar` 现在怎么判断屏幕位置。
   - 画面打开时游戏可能已经 `Time.timeScale = 0`（胜利时会停住），所以**不要用 `Time.deltaTime`** 做任何事；高亮用不着动画就不做动画。
   - 走过的路线要记得画：`RouteMap` 只记当前点，不记走过的点。在 `RouteMapView` 里记下每次 `Show` 时的当前点（同一张图按列存起来），`Show` 一张**新的**图时清空。如果这样不够，可以在 `RouteMap` 里加一个只读的"走过的站点列表"（`MoveTo` 时追加），二选一，写进回报。
   - 每次 `Show` 重新生成站点和线的物体可以（不频繁）；`Update` 里不要分配垃圾。
2. 生成器 `PrototypeSceneBuilder`：在 HUD 画布上加一个全屏、默认隐藏的路线图画面（半透明深色背景 + 上面的东西），挂 `RouteMapView` 并填好引用（字体用现在的 `LegacyRuntime.ttf`，排序要在其他 HUD 上面、在失败画面下面或者同级都行）。**这次不要让任何东西调用 `Show`**。
3. 测试：`Assets/_MMF/Tests/EditMode/RouteMapTests.cs` 不用改，除非你在 `RouteMap` 里加了"走过的站点列表"，那就给它加测试。

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，序列化引用都不为空；全部 EditMode 测试通过
- [ ] 平时进 Play 看不到路线图，游戏和以前完全一样
- [ ] （Claude 用脚本验证）Play 中对 `RouteMapView` 调 `Show(一张默认图)`：能看到 3 列 1 / 3 / 2 个站点和连线，普通 / 难颜色不同、有字，第 1 列站点高亮，第 2 列 3 个点都可点；点第 2 列某个点发出 `StationChosen(该序号)`；点第 1 列或空白处不发出
- [ ] `MoveTo` 到第 2 列某点后再 `Show`：走过的点和线变暗，当前点在第 2 列，第 3 列里只有连着的点可点，去不了的点变暗
- [ ] `Time.timeScale = 0` 时也能点

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/UI/RouteMapView.cs` | 新增 | 路线图画面 + 点选 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只加：建路线图画面、挂 `RouteMapView`、填引用；其他不动 |
| `Assets/_MMF/Scripts/Run/RouteMap.cs` | 可选修改 | 只在需要时加"走过的站点列表"；其他不动 |
| `Assets/_MMF/Tests/EditMode/RouteMapTests.cs` | 可选修改 | 只在改了 `RouteMap` 时给新列表加测试 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`ProjectSettings/`、`Packages/`、`Assets/_MMF/Data/Tuning/*.asset`、`Assets/_MMF/Data/Resources/`
- **这次不做**（T024c）：打赢后打开路线图、选完进下一站、带东西走、"第 2/3 站"HUD、通关画面、普通 / 难数值生效、谁生成路线图
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法

## 给用户的试玩步骤
这一步平时看不到。T024c 接上之后，打赢一站就会出现这个画面。
