# T048a — 顾客散在大地图上，遇到后才开始恶化

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"大地图和开车 / 顾客在哪"。

## 目标
开局有 6 个顾客散在地图各处：兔族多在森林、猫族多在草原，一部分到处走。玩家没见过的顾客不会恶化。

## 要做的事
1. **`Scripts/Data/CustomerWorldTuning.cs`**（`TuningGroup("顾客分布", 26)`，新数值文件；`CustomerTuning` 和队友的 `Combat Prototype` 共用，不能改它的数）：开局有几个 6、场上最多几个（不算车上的）6、出现时离餐车最近几格 15、到处走的几率 0.3（0～1）🟡。补一个的间隔继续用 `CustomerTuning` 的 35 秒。
2. **`SpeciesDefinition`** 加"主要在哪"（`CustomerWander.Area`，默认到处）：兔族 = 森林，猫族 = 草原。现有的两个种族 `.asset` 里没有这个字段，由生成器补上，做法照 `_favoriteTags` 那段；用户以后改成别的值，生成器不能改回来（要能分清"还没填"和"用户选了到处"）。
3. **`CustomerSpawner`**：接上新数值文件时（没接时行为和现在完全一样，`Combat Prototype` 就是没接）：
   - 先抽种族，再按"到处走的几率"决定这个顾客的范围是"到处"还是种族的主要地区，用 `CustomerWander.SetRange` 设好；游荡一直在自己的范围里。
   - 出生点在他的范围里、离餐车够远、不压到树 / 别的东西、**在镜头外面**。32 次找不到就这次不生、下一帧再试，不算一次间隔；不能把顾客生到眼前或离车太近来凑数。
   - 开局 6 个尽量散开：互相至少隔 8 格 🟡（写成常量即可），实在放不下才放宽。
   - "离餐车最近几格"只管出生；平时游荡离车的距离还是原来的规则。
4. **没见过的不恶化**：顾客第一次出现在画面里之前，进度不动；出现过一次以后一直照原规则恶化（离开画面也继续）。只在接了新数值文件的场景里这样。被打、被搬、坐下也算遇到。
   - "在不在画面里"写成 `Scripts/Core/CameraView.cs` 一个静态方法（给地面坐标和余量，返回在不在当前镜头里；镜头是 45° 平行投影），后面丧尸出生（T049）和屏幕边提示（T050）也要用。人身上任何一部分露出来就算看见。
5. `CustomerTuning` 里"开局有几个""场上最多几个"在主场景不再起作用：只改这两个**标签文字**，后面加"（只用于队友的测试场景）"，不改字段和数值。

**不做**：香味（T048b）；丧尸出生点（T049）；屏幕边提示（T050）。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：范围分配的比例、出生点满足范围 / 离车距离 / 互相距离、没见过不恶化而见过以后按时间恶化、`CameraView` 的边界
- [ ] Play：开局 6 个，都离车 ≥ 15、都不在画面里、不在树里；开很多次局，兔族约 85% 在森林（主要地区 + 到处走的一半），猫族同理在草原；放着不动 3 分钟，没见过的顾客进度还是开局值；走过去看见一个，只有他开始掉；带走 1 个绑上座位后会补 1 个，场上不超过 6 个
- [ ] `Combat Prototype` 场景没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/CustomerWorldTuning.cs`、`Scripts/Core/CameraView.cs`、`Tests/EditMode/CustomerDistributionTests.cs` | 新增 | |
| `Scripts/Combat/CustomerSpawner.cs`、`Scripts/Combat/Customer.cs`（或一个新的小脚本 `Scripts/Combat/CustomerEncounter.cs`） | 修改 | 第 3、4 条 |
| `Scripts/Combat/CustomerWander.cs` | 修改 | 只在选点需要传距离时 |
| `Scripts/Data/SpeciesDefinition.cs`、`Scripts/Data/CustomerTuning.cs` | 修改 | 第 2 条、第 5 条两个标签 |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs`、`Editor/SceneBuild/Prototype/PrototypeSpecies.cs`、`Editor/PrototypeSceneBuilder.cs` | 修改 | 只接上 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`、`ProjectSettings/`；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
