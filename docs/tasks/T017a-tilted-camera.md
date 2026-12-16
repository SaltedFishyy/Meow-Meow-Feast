# T017a — 镜头改成斜 45° 透视，鼠标指到地面

> 给 Codex：先读 `AGENTS.md`（尤其是 "Tunable gameplay values (数值)"），再读本说明书、`docs/ART.md`（全部）和 `docs/GDD.md` §5.2（镜头规则）。
> 画面要改成斜着看的 2.5D（`docs/ART.md`）。这是第 1 步，**只改镜头和鼠标**。玩法照旧在 XY 平面（z = 0）上算，Physics2D 不动。

## 现状
- `MMF.Core.FollowCamera`：正交镜头（`orthographicSize`），看 XY 平面；车里 / 车外大小、进出车平滑滑动和拉近拉远、车外固定在地图中间（开关）、跟随延迟、地图边缘限制（`ApplyBounds`）、车里时往下偏移背包栏高度（`InsidePosition`）。
- `MMF.Player.PlayerInputReader.TryGetMouseWorldPosition`：用 `ScreenToWorldPoint` 算鼠标的世界位置（攻击、扔东西瞄准、工坊武器都用它）。
- 生成器 `CreateCamera`：建正交镜头，位置 (0, 0, -10)。

## 目标
1. **镜头改成透视、斜着往下看**：
   - 地面是 XY 平面（z = 0），"往上"（离开地面）是 **−Z** 方向。画面上方 = 世界 +Y（远处），下方 = −Y（近处），和现在一样。
   - 镜头绕 X 轴倾斜，俯角 = 新数值"镜头俯角（度）"（45 🟡；90 = 正上方往下看，和现在的方向一样）。镜头始终看着一个**地面上的焦点**（就是现在 `FollowCamera` 算出来的那个位置：车中间 / 地图中间 / 跟随玩家），镜头放在焦点的斜后上方。
   - 视野角 = 新数值"镜头视野角（度）"（30 🟡）。
   - **"镜头大小"的意思不变**：镜头离焦点的距离要让**画面正中那一行**看到的地面上下范围 ≈ 大小 × 2（车里 / 车外大小、拉近拉远的平滑过渡都照旧，只是从改 `orthographicSize` 变成改距离）。
   - 车里时往下偏移背包栏高度、地图边缘不露出地图外面：按透视后**地面上实际看到的范围**（屏幕四个角对应到地面的点）来算，近似即可，不要露出地图外面太多；做不到完全精确就在回报里写明。
   - 现有的车外固定、跟随延迟、进出车滑动全部照旧。
2. **鼠标指到地面**：新的小工具（例如 `MMF.Core.GroundPicker`，静态方法或组件都行）：从镜头穿过屏幕点打一条射线，和地面 z = 0 求交点，返回地面上的 XY。`PlayerInputReader.TryGetMouseWorldPosition` 改用它（射线和地面不相交时返回 false）。`FollowCamera` 算可见地面范围也用它（或者同一套数学）。
3. **数值**：在 `CameraTuning`（数值窗口"镜头"组）加两个：
   | 字段 | 中文名 | 默认 |
   |---|---|---|
   | `_pitch` | 镜头俯角（度） | 45 |
   | `_fieldOfView` | 镜头视野角（度） | 30 |
   Play 中改了立刻生效。已有的 `CameraTuning.asset` 不覆盖。加合理的 `Range`。
4. 生成器：镜头改成透视（`orthographic = false`），填好引用。镜头的位置和旋转由 `FollowCamera` 在 Play 时算；编辑模式下给一个大概的初始倾斜就行。

## 这次不做（留给后面）
- 图片立起来、影子、头顶的字面向镜头（T017b）
- 餐车 / 锅台立体化、前墙透明（T017c）
- 光照（T017d）
- `PanCookingView` 的"头顶小锅"模式（数值开关关掉时才用）里用了 `orthographicSize`：这次**不改**，关掉开关时位置可能不对，T017b 处理。默认的右边窗口模式是屏幕界面，不受影响。
- `MapBounds` 的下墙位置（按背包栏高度算的）这次不改；如果明显不对，写进回报。

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，引用都不为空；全部 EditMode 测试通过
- [ ] Play：画面斜着看（地面上方远、下方近，有透视），WASD 照常走
- [ ] 车外跟随 / 车外固定（开关）、进出车平滑滑动和拉近拉远都照旧；车里时餐车完整在背包栏上方
- [ ] 走到地图边缘，画面基本不露出地图外面
- [ ] 鼠标瞄准对：左键攻击朝鼠标指的地面方向；右键扔东西的箭头指向鼠标；举锅台的放置预览跟着鼠标；背包拖进锅（右边窗口）照旧
- [ ] 数值窗口"镜头"组多了"镜头俯角（度）""镜头视野角（度）"，Play 中调了立刻变；俯角调到 90 时看起来接近以前的正上方视角

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Core/GroundPicker.cs`（名字可以自己定） | 新增 | 屏幕点 → 地面点 |
| `Assets/_MMF/Scripts/Core/FollowCamera.cs` | 修改 | 透视、倾斜、按距离缩放、地面范围限制 |
| `Assets/_MMF/Scripts/Data/CameraTuning.cs` | 修改 | 只加 2 个数值 |
| `Assets/_MMF/Scripts/Player/PlayerInputReader.cs` | 修改 | 只改 `TryGetMouseWorldPosition` |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只改 `CreateCamera` 和需要的引用 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

如果发现别的脚本也用到了 `orthographicSize` / `ScreenToWorldPoint` 并且会因此坏掉，**先不要改**，写进回报（`PanCookingView` 已知，见上）。

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**（LF）、不加 / 删 BOM）
- 不改玩法、不改 Physics2D、不改其他数值
- `Update` / `LateUpdate` 里不要 `Find`、`GetComponent`、分配垃圾
- 有不清楚的地方写进回报的"疑问"，不要自己决定

## 给用户的试玩步骤
1. 菜单 `MMF/Build Prototype Scene`，按 Play。
2. 画面变成斜着往下看，上面远、下面近；走路、进出车、打怪、扔东西照旧。
3. `MMF → 数值` →"镜头"：调"镜头俯角"（90 = 以前的正上方）和"镜头视野角"看看效果。
