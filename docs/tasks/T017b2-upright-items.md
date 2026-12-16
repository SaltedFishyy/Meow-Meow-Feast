# T017b2 — 画面 2.5D ②b：地上的物品、扔出去的东西立起来

> 给 Codex：先读 `AGENTS.md`，再读本说明书、`docs/ART.md` §3、§4。
> T017a、T017b1 已完成：镜头斜着看（透视）；玩家、团子、顾客用 `MMF.Core.UprightVisual` 立起来（结构：根物体（物理）→ `Upright`（`SortingGroup` + `UprightVisual`）→ `Visual Center` → 图片；脚下平铺一个 `WhiteCircle` 影子）。2D 渲染器按 Y 轴排前后（Custom Axis (0, 1, 0)）。玩法照旧在 XY 平面。

## 现状
- 地上的物品 `MMF.Player.WorldItem`：`SpriteRenderer` 在根物体上（`RequireComponent`），`Initialize` 设图片、颜色、`transform.localScale` 大小。来源：生成器在场景里放的测试物品、`PlayerBackpack` 丢东西 / 扔出去停下后、`MonsterDrops` 掉落（运行时 `AddComponent<SpriteRenderer>` + `AddComponent<WorldItem>`）。
- 扔出去的东西 `MMF.Player.ThrownItem`：同样 `SpriteRenderer` 在根物体上，由 `PlayerBackpack` 运行时创建（`sortingOrder = 1`）。

## 目标
1. 地上的物品和扔出去的东西都**立起来面向镜头**，脚（图片下边缘）踩在物品的位置上，脚下一个小影子（和角色一样的做法，大小跟着物品）。前后遮挡和角色一致（同一套排序：站着的东西用同一个 sorting order，按 Y 排）。
2. 用和角色**同一个** `UprightVisual`，不要再写一个相似的组件。运行时创建的物品也要能用：例如给 `UprightVisual` 加一个静态的创建方法（建好 `Upright` / `Visual Center` / 图片 / 影子并返回图片的 `SpriteRenderer`），生成器（角色）和运行时（物品）都调用它，避免两份一样的代码。生成器里现有的 `CreateCharacterVisual` 如果能改成调用这个方法就改，结果必须和现在一样。
3. `WorldItem`、`ThrownItem` 改成用子物体上的图片（不再要求根物体有 `SpriteRenderer`）；大小、颜色、闪烁 / 消失前的效果（如果有）照旧。物品的拾取、碰撞、扔出去的平移 / 滑动 / 弹开 / 喂顾客都**不变**。
4. `PlayerBackpack`、`MonsterDrops` 创建物品的地方相应改掉（不再在根物体上加 `SpriteRenderer`）。

## 这次不做（留给后面）
- 锅台、锅里的食物、头顶小锅画面、举锅台的放置预览、餐车（T017c）
- 扔东西时的箭头（`ThrowArrow`，平铺在地上是可以的，不改）
- 光照（T017d）

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，引用都不为空；全部 EditMode 测试通过
- [ ] Play：场景里的蘑菇、打死团子掉的东西、Q 丢下的东西、右键扔出去的东西都立着、面向镜头、脚下有小影子
- [ ] 捡起、丢、扔（平移、滑动、撞墙弹回、撞怪弹开）、喂顾客、地上物品到时间消失，和以前一样
- [ ] 物品和角色之间前后遮挡对
- [ ] 没有重复的"立起来"代码（角色和物品用同一个组件 / 方法）

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Core/UprightVisual.cs` | 修改 | 加运行时也能用的创建方法 |
| `Assets/_MMF/Scripts/Player/WorldItem.cs` | 修改 | 用子物体上的图片 |
| `Assets/_MMF/Scripts/Player/ThrownItem.cs` | 修改 | 用子物体上的图片 |
| `Assets/_MMF/Scripts/Player/PlayerBackpack.cs` | 修改 | 只改创建物品的地方 |
| `Assets/_MMF/Scripts/Combat/MonsterDrops.cs` | 修改 | 只改创建物品的地方 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 场景物品、角色改用同一个创建方法 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**（LF）、不加 / 删 BOM）
- 不改玩法、Physics2D、数值
- `Update` / `LateUpdate` 里不要 `Find`、`GetComponent`、分配垃圾；创建物品时分配可以
- 有不清楚的地方写进回报的"疑问"，不要自己决定

## 给用户的试玩步骤
1. Play：地上的蘑菇立着，脚下有影子。
2. 打团子、捡掉落、Q 丢、右键扔：东西都立着，玩起来和以前一样。
