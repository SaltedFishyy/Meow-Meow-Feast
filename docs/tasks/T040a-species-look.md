# T040a — 猫族、兔族的样子

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"种族和偏好"第 1、2 条。

## 目标
顾客出现时随机是猫族或兔族，各一半，在地图上一眼分得出。偏好是下一个任务。

## 要做的事
1. 新 `Scripts/Data/SpeciesDefinition.cs`（`[TuningGroup("种族", 21)]`，每族一个文件，中文 `TuningLabel`）：名字、颜色、样子（Sprite）、出现比重（默认 1，按比重随机）。
2. `CustomerSpawner` 加种族列表，每次出现按比重随机一个交给顾客。比重全是 0 时平均随机。列表为空时（队友的 `Combat Prototype` 场景）保持原来的样子，不报错。
3. `Customer` 记住自己的种族，公开只读属性 `Species`；显示时换成种族的图和颜色。
   - 颜色现在到处读 `_definition.Color`（被打闪白后还原、治愈变亮）。`Monster` 改成有一个自己的底色，默认就是 `_definition.Color`，顾客出现时换成种族的颜色；`Monster` 和 `Customer` 里用到的地方都读它。其他怪物的表现不变。
   - 晕倒、被扛、坐下、变亮时，都还认得出是哪一族。
4. **占位图**：生成器画 `CatCustomer.png`、`RabbitCustomer.png`（缺了才画，设置和 `PrototypeFurniture.LoadCard` 一样用点采样、64 像素 / 格）。
   - 脸和现在的方块一样 1×1 格、脚底位置不变；耳朵**往上多出来**：猫两个三角耳朵（高约 0.3 格），兔两只长耳朵（高约 0.55 格）。sprite 的中心点放在脸的中心，这样站立、碰撞、影子都和原来一样。
   - 白底灰度，用颜色染；画上深色的眼睛、鼻子（猫加胡须，兔加门牙），耳朵外的地方透明。
   - 默认颜色（避开玩家的橙色、丧尸的紫色）：猫 = **浅蓝**（0.55, 0.8, 1），兔 = **浅粉**（1, 0.72, 0.82）。
5. 头上的进度条往上挪，不挡耳朵，也不被耳朵挡（兔耳朵最高处以上），两族同一高度。
6. 变成丧尸：沿用现在的丧尸样子。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的种族数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：按比重挑种族（1:1、3:0、全 0、空列表）
- [ ] Play：两族都会出现，耳朵和颜色都不同；被打闪白后变回自己的颜色；晕、扛、坐、治愈变亮都正常；变丧尸后是丧尸样子
- [ ] 碰撞、走路、绑座位和以前一样；动物、丧尸、团子的样子不变

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/SpeciesDefinition.cs`、`Tests/EditMode/SpeciesDefinitionTests.cs`、`Editor/SceneBuild/Prototype/PrototypeSpecies.cs` | 新增 | |
| `Scripts/Combat/CustomerSpawner.cs`、`Scripts/Combat/Customer.cs`、`Scripts/Combat/Monster.cs` | 修改 | 第 2、3 条 |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 修改 | 只在 `CreateCustomers` 里接上种族、挪进度条 |

场景和 `.asset`、图片由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`；已有的序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

