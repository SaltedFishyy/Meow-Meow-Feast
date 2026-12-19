# T022b — 有东西走到背包栏后面时，背包栏变半透明

> 给 Codex：先读 `AGENTS.md`，再读本说明书、`docs/GDD.md` §5.2（"背包栏和可走范围"那条）、§5.4"显示"。
> "背包栏不挡人"组合方案第 2 步（共 3 步）。T022a 已完成：背包栏在屏幕左下角（"Backpack Row"，整行 `localScale` 0.78）。**这次只做 b。**

## 现状
- 所有立着的东西都用 `MMF.Core.UprightVisual`：玩家、团子、顾客（生成器 / 运行时）、地上物品和扔出去的东西（`WorldItem` / `ThrownItem`）、武器子弹（`WorkshopWeaponView`）。结构：根物体 → `Upright`（`SortingGroup` + `UprightVisual`，字段 `_body` 是图片的 `SpriteRenderer`）→ `Visual Center` → 图片；影子在根物体下。
- 背包栏是 Screen Space Overlay 画布上的 "Backpack Row"（`BackpackBar._row`）。

## 目标（用户 2026-12-18 决定，透明度、快慢是暂定，以后再调）
1. 任何**立着的东西的图片**（`UprightVisual` 的 `_body`；**不算影子**）在屏幕上和背包栏这一行**有重叠**时，整个背包栏淡到半透明：**透明度 0.35** 🟡，淡入淡出 **0.15 秒** 🟡。没有任何东西重叠时淡回不透明。
2. 半透明时背包栏照常能用：选格高亮、拖放（`SlotAtScreenPoint`、拖进锅 / 拖回背包栏）都不受影响。
3. 被隐藏 / 未激活的东西不算（例如对象池里没在用的子弹、倒地以外被关掉的物体）。

## 实现要求
- 新加一个脚本 `Assets/_MMF/Scripts/UI/BackpackBarFade.cs` 只管"判断有没有东西在后面 + 淡入淡出"，不要把逻辑塞进 `BackpackBar`。用 `CanvasGroup.alpha` 控制透明度（不要动 `blocksRaycasts` / `interactable`）。
- 需要知道"现在有哪些立着的东西"：给 `UprightVisual` 加一个只读的静态"正在启用的列表"（`OnEnable` 加、`OnDisable` 删）和一个读取图片 `SpriteRenderer` 的只读属性。不要每帧 `FindObjectsByType`。
- 重叠判断用屏幕空间：图片 `bounds` 投到屏幕上的矩形 vs 背包栏这一行在屏幕上的矩形。
- `LateUpdate` 里不要分配垃圾（不要 `new` 数组 / 列表、不要 LINQ、不要字符串拼接）。
- 透明度 0.35、淡入淡出 0.15 秒是**界面效果**，放在 `BackpackBarFade` 的序列化字段上（由生成器设置），不用进数值窗口。
- 生成器：在背包栏上加 `CanvasGroup` 和 `BackpackBarFade`，填好引用。

## 这次不做
- 删看不见的下墙、改镜头边界（T022c）
- 右下角第二个背包栏

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，序列化引用都不为空；全部 EditMode 测试通过
- [ ] Play：平时背包栏不透明；把玩家 / 团子 / 掉落物放到背包栏后面（屏幕左下角），背包栏 0.15 秒内淡到半透明；离开后淡回来
- [ ] 只有影子碰到背包栏、图片没碰到时，不变透明
- [ ] 半透明时选格、拖进锅 / 拖回背包栏照常
- [ ] 角色、物品、子弹的立起来效果和以前完全一样

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/UI/BackpackBarFade.cs` | 新增 | 判断重叠 + 淡入淡出 |
| `Assets/_MMF/Scripts/Core/UprightVisual.cs` | 修改 | 只加静态启用列表、`OnEnable` / `OnDisable`、图片只读属性；其他不动 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只加：背包栏上的 `CanvasGroup` + `BackpackBarFade` 和引用 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`ProjectSettings/`、`Packages/`、`Assets/_MMF/Data/Tuning/*.asset`
- 有不清楚的地方写进回报的"疑问"，不要自己决定

## 给用户的试玩步骤
1. 运行菜单 `MMF/Build Prototype Scene`，按 Play。
2. 走到屏幕左下角，让人站到背包栏后面：背包栏变半透明，能看到后面的人；走开变回来。
