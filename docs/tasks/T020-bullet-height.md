# T020 — 武器子弹抬到身体高度 + 脚下影子

> 给 Codex：先读 `AGENTS.md`，再读本说明书、`docs/ART.md` §3、§4。
> 背景：画面是斜 45° 的 2.5D（T017）。玩家、团子、顾客、地上物品都用 `MMF.Core.UprightVisual` 立起来（结构：根物体 → `Upright`（`SortingGroup` + `UprightVisual`）→ `Visual Center` → 图片；脚下平铺 `WhiteCircle` 影子）。2D 渲染器按 Y 轴排前后（Custom Axis (0, 1, 0)）。玩法（移动、命中）照旧在 XY 平面上算。

## 现状 / 问题
- 武器工坊的子弹由 `MMF.Combat.WorkshopWeaponView` 显示：一个**平贴在地上**的青色方块，`sortingOrder = 20`，**永远画在所有东西上面**，位置就是子弹在地面上的判定位置 `SkillProjectile.Position`。
- 命中判定（队友的 `LocalPackages/com.emilycai.ability-studio`）只看敌人脚下一圈，是对的、按整段路线检查，不改。
- 结果：子弹从敌人脚后面擦过时没打中（正确），但屏幕上它从敌人立起来的身体图片上划过、又画在前面，看起来像"穿过了敌人"。

## 目标（用户 2026-12-18 确认）
1. **子弹画在空中**：子弹图片立起来面向镜头（和角色一样的做法），并且从地面往上抬一个"子弹高度"🟡（默认 **0.4**，大约团子身体一半高），看起来在身体高度飞。
2. **脚下影子**：子弹在地面上的判定位置画一个小影子（和角色 / 物品一样的 `WhiteCircle` 影子，大小跟子弹大小走），影子的位置 = 真正判定的位置。
3. **前后遮挡**：子弹按和角色、物品**同一套排序**（站着的东西同一个 sorting order，按地面 Y 排），从敌人身后飞过时被敌人身体挡住，在敌人前面时挡住敌人。不再用 `sortingOrder = 20` 永远在最上面。
4. **新数值**：新建数值文件 `VisualTuning`（数值窗口里的组名"画面"，排在现有组后面），只放一个字段"子弹高度" `_bulletHeight`，默认 0.4，`Min(0f)`。生成器只在文件不存在时创建（不覆盖已有的），并把它接到需要的组件上。改了数值，下一发子弹就生效（不用重开 Play 更好；做不到就写进回报）。

## 实现提示（技术细节你决定，但要满足下面几点）
- 优先复用 `UprightVisual`，不要再写一个相似的"立起来"组件。如果需要"往上抬一段"的能力，给 `UprightVisual` 加一个可选的抬高（默认 0，角色和物品的结果必须和现在完全一样）。
- 子弹的根物体放在地面判定位置上（排序按它的 Y），图片在它下面抬高显示，影子在根物体上平铺。
- 子弹对象池照旧（`_shots` 复用），`LateUpdate` 里不要分配垃圾、不要 `Find` / `GetComponent`（创建时可以）。
- 范围外框（圆 / 矩形 / 扇形 `Outline`）是地上的范围提示，**不改**，继续平铺在地上。

## 这次不做
- 不改命中判定、敌人挨打范围、子弹速度 / 大小（都在队友的武器工具里）
- 不改瞄准预览 `WorkshopAttackPreview`
- 不改扔出去的食物（`ThrownItem`）
- 不加光照、拖尾、特效

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，序列化引用都不为空；全部 EditMode 测试通过
- [ ] 数值窗口 `MMF → 数值` 里出现"画面"组和"子弹高度"，默认 0.4
- [ ] Play：夹子打出的子弹在空中（身体高度）飞，脚下有一个小影子跟着走
- [ ] 子弹从团子身后飞过时被团子挡住；在团子前面时挡住团子
- [ ] 打中 / 没打中的判定和以前完全一样（只改画面）
- [ ] 子弹高度调成 0 时，子弹图片落在影子上（贴地）
- [ ] 角色、物品的立起来效果和以前完全一样

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Data/VisualTuning.cs` | 新增 | "画面"数值组，只有"子弹高度" |
| `Assets/_MMF/Scripts/Combat/WorkshopWeaponView.cs` | 修改 | 只改子弹的显示（创建和每帧更新）；范围外框不动 |
| `Assets/_MMF/Scripts/Combat/WorkshopWeaponController.cs` | 修改 | 只加：拿到 `VisualTuning` 并交给 view（序列化引用） |
| `Assets/_MMF/Scripts/Core/UprightVisual.cs` | 修改（需要时） | 只加可选的抬高，默认行为不变 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只加：缺失时创建 `VisualTuning.asset`，接到玩家的 `WorkshopWeaponController` |
| `Assets/_MMF/Data/Tuning/VisualTuning.asset` | 由生成器创建 | — |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`（队友的武器工具）、`ProjectSettings/`、`Packages/`
- 不要覆盖已有的数值文件（`Data/Tuning/*.asset` 里有用户调过的值）
- 有不清楚的地方写进回报的"疑问"，不要自己决定

## 给用户的试玩步骤
1. 运行菜单 `MMF/Build Prototype Scene` 生成场景，按 Play。
2. 走出车，选中夹子，左键朝团子打：子弹在身体高度飞，地上有个小影子。
3. 朝团子旁边擦着打：子弹从团子身后过时被挡住，不再像穿过身体。
4. `MMF → 数值` → "画面" → 子弹高度，改大改小看看效果。
