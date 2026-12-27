# T040b — 喜欢的菜效果 ×1.5

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"种族和偏好"第 3 条。

## 要做的事
1. `SpeciesDefinition` 加"喜欢的标签"（`DishDefinition.Tags`）和一个判断：这道菜有没有**任何一个**喜欢的标签。生成器：只在新建种族文件时、或者标签还是"无"时填默认值：猫 = 肉，兔 = 菌。
2. `CustomerTuning` 加"吃到喜欢的菜，效果乘几" = 1.5（`Min(0)`）。
3. `Customer.TryFeed`：喜欢的菜，停住秒数和加的进度都乘这个数，再交给 `CustomerCondition`（连着吃小食的减半照旧再乘）。不喜欢的照常。没有种族的顾客照常。
4. `Customer` 加事件 `FavoriteEaten`，吃到喜欢的菜、效果生效时发出（下一个任务冒爱心用）；没吃成的不发。要在治愈处理之前发出，治好的那一口也算。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：猫吃煎肉 +60、兔吃煎肉 +40、兔吃煎蘑菇停 45 秒、兔吃蘑菇汤停 60 秒 +15、两族吃肉菇汤都 +90、两族吃乱炖都 +15、连着吃减半、事件次数对
- [ ] 数值窗口"种族"组有"喜欢的标签"，"顾客"组有倍数

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/SpeciesDefinition.cs`、`Scripts/Data/CustomerTuning.cs`、`Scripts/Combat/Customer.cs` | 修改 | 第 1～4 条 |
| `Editor/SceneBuild/Prototype/PrototypeSpecies.cs` | 修改 | 只填默认标签 |
| `Tests/EditMode/CustomerPreferenceTests.cs` | 新增 | |

场景和 `.asset`、图片由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`；已有的序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

