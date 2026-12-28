# T051b2 — 挡住玩家的树变半透明

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"大地图和开车 / 环境"。T051b 已经做完。

## 目标
玩家走进密林的小路，也一直看得见自己。

## 要做的事
1. **`Scripts/Core/TreeFade.cs`**（新增）：
   - 只有**在画面上真的盖住玩家身体**、并且排在玩家前面的树变淡。别的树不变；顾客、蘑菇、丧尸、动物被挡住时树不变【定】。
   - 变淡和恢复都用 0.15 秒左右过渡，不闪。走来走去时，边上的树不能来回跳。
   - 树的影子不变。玩家在车里、开车时没有树变淡。
   - 玩家倒地时一样有效。
2. **数值**（`ForestTuning`）：加"挡住玩家时树的透明度" 0.35 🟡，Play 时改立刻生效。
3. 树有上百棵：不每帧 `GetComponent`、不产生 GC；只检查玩家附近的树。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：盖住 / 没盖住、在前面 / 在后面的判断
- [ ] Play：在每块森林的小路里走，玩家一直看得见；走开后树恢复；只有顾客被挡时树不变；没有掉帧
- [ ] `Combat Prototype` 场景没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Core/TreeFade.cs`、`Tests/EditMode/TreeFadeTests.cs` | 新增 | |
| `Scripts/Core/ForestTrees.cs` | 修改 | 只提供树的图 |
| `Scripts/Data/ForestTuning.cs` | 修改 | 只加 1 个数 |
| `Editor/SceneBuild/Prototype/PrototypeWorld.cs`、`Editor/PrototypeSceneBuilder.cs` | 修改 | 只接上 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`、`ProjectSettings/`；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
