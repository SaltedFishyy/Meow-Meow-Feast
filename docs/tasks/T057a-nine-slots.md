# T057a — 9 格背包 ①：格数、叠放、数字键和滚轮

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.4"背包"。

## 目标
底下那排 5 格物品栏以后会换成 9 格背包面板（T057b）。这一步先把规则准备好，界面还是旧的那排（会暂时变成 9 格，不用管好不好看）。

## 要做的事
1. `BackpackTuning` 代码默认值：格数 5 → **9**，每格 3 → **5**。`BackpackTuning.asset` 由 Claude 改，你不要动。
2. 数字键 **1–9** 选格（现在只有 1–5）。格数在数值里调小时，超出格数的数字键没反应（不要夹到最后一格）。
3. **滚轮跳过空格子**：往下 = 后面最近一个有东西的格子，往上 = 前面最近一个；那个方向没有东西了就不动；不循环。现在选中的格子本身是空的时也一样找。规则写进 `BackpackModel`，不依赖引擎，能测。
4. **能不能叠**：食材和焦土能叠，一格最多"每格最多叠几个"；**做好的菜**（`ItemDefinition.Dish` 不为空，包括汤）和**武器**（`WorkshopWeapon` 不为空）**一格只放 1 个**，每个都占新的格子。放进去和"放不放得下"的判断（`CanAdd`）必须用同一套规则。规则只写一处，写进 `BackpackModel`（传入这种东西的上限），不依赖引擎。
5. 其他照旧：数字键可以选到空格子（= 空手）；换格子时取消蓄力、取消攻击等。

**不做**：面板、手上格子、拖放、Shift+左键。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 全过（除了已知 3 个队友叉子测试）；补测试：滚轮跳过空格、两头不动、全空不动、选中的是空格时；超出格数的数字键；菜和武器不叠、食材和焦土叠到上限；只剩没叠满的同类菜格子时算放不下
- [ ] 数字键 1–5 和其他按键照旧；`Combat Prototype` 场景没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 改哪部分 |
|---|---|
| `Scripts/Data/BackpackTuning.cs` | 两个默认值 |
| `Scripts/Player/BackpackModel.cs` | 滚轮选格的规则、每种东西的上限 |
| `Scripts/Player/PlayerBackpack.cs` | `SelectSlot`、`ScrollSlot`、`TryAdd`，加一个 `CanAdd(ItemDefinition)` |
| 其他直接调用 `Model.CanAdd` / `Model.TryAdd` 的脚本 | 只把那一处调用换成 `PlayerBackpack` 的 |
| `Scripts/Player/PlayerInputReader.cs` | 数字键 5 → 9 |
| `Input/MMFControls.inputactions` | 加 `SelectSlot6`–`SelectSlot9`（数字键上排，和现有 5 个写法一样） |
| `Editor/PrototypeSceneBuilder.cs` | 只有 `requiredActions` 那一行 |
| `Tests/EditMode/BackpackModelTests.cs` | 测试 |

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `.asset`、场景、`LocalPackages/`、`ProjectSettings/`；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
