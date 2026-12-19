# T022a — 背包栏挪到左下角、缩小

> 给 Codex：先读 `AGENTS.md`，再读本说明书、`docs/GDD.md` §5.4"显示"、§5.10。
> 这是"背包栏不挡人"组合方案的第 1 步（共 3 步）：a 挪到左下角并缩小 → b 有东西在后面时变半透明 → c 删掉看不见的下墙、镜头多留位置。**这次只做 a。**

## 现状
- 生成器 `PrototypeSceneBuilder` 建 "Backpack Canvas"（Screen Space Overlay，CanvasScaler 参考分辨率 1280 × 720）和 "Backpack Row"：锚点在屏幕**下方正中间**，离底边 20，大小由 `BackpackBar.Start` 按格子算（格子 110 × 72，间距 8，字号 18）。
- 其他东西会读这一行的位置：`MapBounds`（背包栏上沿 → 下墙位置、`BackpackScreenFraction`）、`FollowCamera`（车里镜头往上挪）、`PanCookingView`（小锅不压到背包栏）、拖放（`BackpackBar.SlotAtScreenPoint`、`PanDragInput`）。

## 目标（用户 2026-12-18 决定，数值是暂定，以后再调）
1. 背包栏放到**屏幕左下角**：离左边、下边各 **20**（参考分辨率像素）。
2. 整条**缩小到原来的约 0.78 倍**（格子高 72 → 约 56），格子、间距、色块、字都按同样比例缩小，看起来和现在一样，只是小一点。实现方式你决定（例如整行 `localScale`，或改格子尺寸 / 字号），但要保证：
   - 拖放照常：从背包栏拖进锅、从锅拖回背包栏、`SlotAtScreenPoint` 判断准确；
   - `MapBounds`、`FollowCamera`、`PanCookingView` 读到的背包栏上沿是**缩小、挪位后的真实位置**。
3. 其他行为**全部不变**（下墙、车里镜头往上挪的规则照旧，只是背包栏变矮了，数值自然跟着变）。

## 这次不做
- 变半透明（T022b）
- 删下墙、改镜头边界（T022c）
- 右下角第二个玩家的背包栏

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，序列化引用都不为空；全部 EditMode 测试通过
- [ ] Play：背包栏在左下角，离左边、下边有一点空；比以前小，5 格、选中高亮、色块和字都看得清
- [ ] 1–5 / 滚轮选格、捡东西、Q 丢、右键扔，背包栏显示正确
- [ ] 车里：从背包栏拖进锅、从锅拖回背包栏照常；按 E 放进锅（T015b）照常
- [ ] 玩家在车外往下走，还是停在背包栏上沿附近（下墙跟着新的背包栏高度）

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只改建 "Backpack Row" 的那几行（位置、锚点、缩放） |
| `Assets/_MMF/Scripts/UI/BackpackBar.cs` | 修改（只在需要时） | 只改格子排列 / 尺寸，行为不变 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`ProjectSettings/`、`Packages/`、`Assets/_MMF/Data/Tuning/*.asset`
- 有不清楚的地方写进回报的"疑问"，不要自己决定

## 给用户的试玩步骤
1. 运行菜单 `MMF/Build Prototype Scene`，按 Play。
2. 背包栏在左下角、变小了。
3. 捡东西、选格、丢、扔、拖进锅 / 拖回背包，都和以前一样。
