# T031f — 新方向 ⑥：车上的丧尸打玩家，车里也能用武器

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"异化 / 治愈条"第 4、5 条。

## 目标
1. 顾客在车里变成丧尸后（绑着、放在车里地上、被扛着都算），他留在车里**追着打玩家**，不管离多远。
2. 玩家出车，他就从车门**走出来追**。完全走出车以后就是普通丧尸，规则和外面的一样，不会再进车。
3. 玩家在车里倒地时，他停在原地等；玩家复活后继续打。
4. 车里也能用武器，打车里的丧尸。**车里打不到车外的，车外打不到车里的**（墙和门洞继续挡攻击，和现在一样）。
5. 外面的丧尸和以前一样：不进车、不打车里的玩家。绑在椅子上的顾客不会被丧尸或武器打到。

## 现在的情况（读代码得到的，动手前自己核对）
- `MonsterTargeting.TargetPosition`：玩家在车里就不追；路线 `NextWaypoint` 只会绕着车外走。
- `MonsterAttack.Launch`：玩家在车里就不扣血；`PlayerInRange` 用 `CombatWalls` 挡。
- 两个门洞有只挡怪物的碰撞（`TruckArea._doorBlockers`，`MonsterSpawner` 里对玩家忽略），车上的丧尸会被卡在里面出不来。
- `WorkshopWeaponController`：`CaptureLaunchTargets` 和 `Update` 里，玩家在车里就没有目标、取消攻击。

## 要做的事
1. "在车上" = 丧尸中心在 `TruckArea.ExteriorRect` 里（门洞里也算）。外面的怪物进不来，所以这个判断只会对车上变的丧尸成立。
2. `MonsterTargeting`：在车上时用单独的一段规则：
   - 玩家倒地 → 不追，停在原地；
   - 玩家也在 `ExteriorRect` 里 → 追，直接朝玩家走；
   - 玩家在外面 → 追，先走到近的那个门（按总路程选上门或下门）里侧正中，再直着走出去，走到车外留够 `WallClearance`。
   - 门的路线计算写成能单独测试的静态方法。路线相关的代码如果让这个脚本太长，放到新脚本 `Scripts/Combat/TruckExitRoute.cs`。
3. `MonsterAttack`：玩家和丧尸**同在车里**时可以打到；一个在里一个在外时打不到。车上的丧尸不打餐车。
4. `TurnedZombies.SpawnAt`：在车上出现的丧尸，忽略和两个门挡板的碰撞。其他怪物照旧被挡。需要的引用由 `PrototypeMonsters` 接好。
5. 丧尸在椅子上出现时会和椅子的碰撞框重叠：要能走下来，不能卡住，也不能把玩家弹飞。
6. `WorkshopWeaponController`：去掉"在车里就不能打"的限制；目标只包括**和玩家在同一边**的（都在车里，或都在车外）。目标列表要保持现在的"活的"特性（发射后新出现的敌人也算）。去掉限制后没用的代码删掉。进出车门时，正在蓄力的攻击取消；已经飞出去的不管。
7. 队友的测试里如果有写死"在车里没有目标"的，只改和这条规则直接冲突的断言，并在回报里列出来。
8. 测试 `Tests/EditMode/TruckExitRouteTests.cs`：从车里几个位置出发，反复走路线能从正确的门出来，不穿墙；玩家在上面走上门、在下面走下门；左右两侧选总路程短的。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：4 把椅子上的顾客分别变丧尸 → 都能走下来打车里的玩家；玩家在车里能用武器打死他
- [ ] 玩家出车（上门、下门、站在车左右两侧）→ 丧尸从门走出来追，不穿墙、不卡住
- [ ] 外面的丧尸不进车、打不到车里的玩家；玩家在车里打不到外面的怪
- [ ] 绑着的其他顾客不受伤、进度照常
- [ ] 车外的战斗、打餐车和以前一样

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Combat/TruckExitRoute.cs`、`Tests/EditMode/TruckExitRouteTests.cs` | 新增 | |
| `Scripts/Combat/MonsterTargeting.cs`、`Scripts/Combat/MonsterAttack.cs`、`Scripts/Combat/TurnedZombies.cs` | 修改 | 只加第 2～5 条 |
| `Scripts/Combat/WorkshopWeaponController.cs` | 修改 | 只改第 6 条 |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 修改 | 只接第 4 条的引用 |
| `Tests/Workshop/DemoWeaponTests.cs`、`Tests/WorkshopRuntime/WorkshopMainSceneTests.cs` | 修改 | 只在第 7 条需要时改断言 |

场景由 Claude 用生成器更新，不要手改。数值 `.asset` 文件不要动。这次没有新的玩法数值。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：波次、丧尸不掉食材（g）、蘑菇再长和动物（h）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：把顾客绑到椅子上，不喂他，等进度条走完变丧尸，在车里用武器打他；再试一次，这次跑出车，看他追出来。
