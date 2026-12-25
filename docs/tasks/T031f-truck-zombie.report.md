## 完成情况
- ✅ 相关 4 个程序集编译通过，零报错、零警告。
- ❌ 生成器连续运行 3 次及序列化引用检查，尚未在 Unity 中验证。
- ❌ 新增的 9 个路线测试全部通过，完整 EditMode 测试尚未运行。
- ✅ 已实现车内丧尸追击、攻击、玩家倒地等待及复活后继续追击。
- ✅ 已实现上下门选路、出车追击及完全出车后恢复门挡板碰撞。
- ✅ 已实现车内武器攻击、内外目标隔离及进出车取消蓄力。
- ✅ 保留绑椅顾客的免伤机制、原有车外战斗和攻击餐车规则。

以上玩法相关项目均已完成代码实现，待 Play 验收。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Combat/TruckExitRoute.cs` — 新增出车路线计算。
- `Scripts/Combat/MonsterTargeting.cs` — 增加车内追击、倒地等待和出车逻辑。
- `Scripts/Combat/MonsterAttack.cs` — 增加内外攻击隔离。
- `Scripts/Combat/TurnedZombies.cs` — 处理门挡板和出生重叠碰撞。
- `Scripts/Combat/WorkshopWeaponController.cs` — 开放车内武器，按发射位置筛选动态目标，删除原有车内禁用逻辑。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 接入餐车、门挡板和玩家碰撞框引用。
- `Tests/EditMode/TruckExitRouteTests.cs` — 新增 9 个路线测试。
- `Tests/Workshop/DemoWeaponTests.cs` — 修改 `ForkInIsolatedPrototype` 中与旧规则冲突的 4 条断言，包括发射前目标、跨侧后目标、死亡次数和存活状态。

## 疑问
- 无。

## 决定 / 假设
- 使用 `ExteriorRect` 判断内外，门洞计入车内。
- 暂时忽略出生时重叠的椅子和玩家碰撞，分离后恢复。
- 武器记录发射时所在的一侧，持续枚举该侧新出现的敌人。
- 使用 Unity 现有编译参数进行独立编译，并通过 Unity 自带的 Mono 运行路线测试。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行生成器更新 `Prototype.unity`。
2. 按 Play，将顾客绑到椅子上，不喂食，等待异化。
3. 分别测试四把椅子、车内武器击杀、倒地复活，以及上下门和左右两侧的出车追击。

## 已知问题 / 未完成
- 尚未实际运行 Unity 场景生成器、完整 EditMode 测试及 Play 验收。
- 未修改场景、数值资产或 `LocalPackages/`，保留了工作区原有的资产改动。
- 已检查现有修改文件的换行符，均保持 LF。