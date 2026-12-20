# T030b — 整理：战斗场景生成器按区域拆成几个文件

> 给 Codex：先读 `AGENTS.md`，再读本说明书。
> **整理任务（用户 2026-12-19 同意）**：只整理，**不加功能，生成出来的场景必须和原来完全一样**。第 2 步（共 2 步）。T030a 已完成：共用方法在 `Editor/SceneBuild/BuildAssets.cs`、`BuildObjects.cs`。
> 现在 `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` 约 900 行，地图、餐车、玩家、怪物、顾客、做菜、界面都在一个类里。

## 目标
把 `PrototypeSceneBuilder` 里的方法**原样搬**到按区域分的几个 `internal static class`（命名空间 `MMF.Editor`，放在新文件夹 `Assets/_MMF/Editor/SceneBuild/Prototype/`）：

| 新文件 / 类 | 搬过去的方法 |
|---|---|
| `PrototypeMonsters.cs` | `CreateMonsters`、`CreateCustomers`、`CreateMonster`、`LoadMonsterDrops`、`LoadMonsterPart`、`ConfigureMonsterPart` |
| `PrototypePlayer.cs` | `CreatePlayer`、`CreateCamera` |
| `PrototypeCooking.cs` | `CreateFrying`、`CreatePanCookingViews`、`CreatePanCookingView`、`LoadMark` |
| `PrototypeHud.cs` | `CreateBackpackContent`、`CreatePlayerHealthBar`、`CreateTruckHealthBar`、`CreateRouteMap`、`CreateGameOverScreen`、`UiRect`、`UiText` |
| `PrototypeItems.cs` | `LoadItem` |

- `PrototypeSceneBuilder.cs` 留下：菜单 `Build()`（按顺序调用上面这些）、`CreateTruck`、`RegisterPrototypeScene`、`ValidateReferences`、`ConfigureTransparencySorting`，以及它们需要的常量。
- 被别的类调用的方法改成 `internal`；只在本类里用的保持 `private`。调用处写 `PrototypeMonsters.CreateMonsters(...)` 这种形式（或 `using static`，二选一，全部统一）。
- 方法内容**原样**，只改访问修饰符、所在的类和调用方式。调用顺序不变（生成顺序会影响物体顺序）。不改名字、数值、物体名字、注释内容。
- 搬完以后 `PrototypeSceneBuilder.cs` 里不再有 `using` 用不到的命名空间；新文件里也只留用得到的 `using`。

## 验收标准
- [ ] 编译无报错无警告
- [ ] `PrototypeSceneBuilder.cs` 明显变短（大约 250 行以内），每个新文件只管一个区域
- [ ] 两个场景生成出来和整理前**完全一样**（Claude 会用快照逐行对比，除了 Unity 内部编号）
- [ ] 全部 EditMode 测试结果和原来一样（除了已知 3 个队友叉子测试）

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 新增 | 怪物、顾客、掉落 |
| `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypePlayer.cs` | 新增 | 玩家、镜头 |
| `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypeCooking.cs` | 新增 | 煎锅台、锅的画面 |
| `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypeHud.cs` | 新增 | 背包栏、血条、路线图、结算画面 |
| `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypeItems.cs` | 新增 | 读 / 建食材数据 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 删掉搬走的方法、改调用 |

## 范围限制
- 只动上面清单里的文件；不改格式、**不改换行符**、不加 / 删 BOM
- 不动 `Assets/_MMF/Scripts/`、`Assets/_MMF/Scenes/`、`Assets/_MMF/Data/`、`CampSceneBuilder.cs`、`Editor/SceneBuild/BuildAssets.cs`、`BuildObjects.cs`、`Editor/WeaponWorkshop/`、`TuningWindow.cs`、`LocalPackages/`、`ProjectSettings/`、`Packages/`
- 有不清楚的地方写进回报的"疑问"
