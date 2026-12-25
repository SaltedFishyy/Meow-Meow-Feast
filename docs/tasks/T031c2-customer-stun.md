# T031c2 — 新方向 ③b：顾客被打才还手，打 3 下就晕

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"顾客"。
> 上一步 T031c1 已完成（`CustomerWander`，顾客四处游荡、不攻击）。

## 目标
1. 顾客平时游荡、不攻击；**被武器打中后开始还手**：追玩家、用现在怪物的"蹲一下再扑"打玩家，直到被打晕。永远不打餐车。
2. 被武器打中 **3 下就晕**：倒在地上，变灰压扁，不动、不还手、不会醒，武器也不再打到他。
3. 打顾客**不扣血、打不死**。流血这类持续伤害不算次数。
4. 晕了以后头顶进度条照常往下走，到 0 照样变丧尸。

## 要做的事
1. 新脚本 `Scripts/Combat/CustomerStun.cs`：记录挨了几下、是否还手中（`Provoked`）、是否晕了（`Stunned`），`event StunnedChanged`（晕的那一刻触发一次）。
   - 计数规则写成不依赖场景、能单独测试的代码：同一次攻击在很短时间内多次结算只算一下（见第 4 条的间隔）。
   - 晕的时候：停掉 `Monster`、`MonsterTargeting`、`MonsterAttack`、`MonsterSkillTarget` 和碰撞；身上正在被夹子夹着、被击退的状态要正常结束，不能报错或卡住武器。
2. `MonsterSkillTarget`：同一物体上有 `CustomerStun` 时，武器的直接伤害（`ApplyDamage`）改成"算一下"，照常闪白和后退，但**不扣血**；持续伤害（流血）直接忽略。武器判断"这一下会不会打死"时，顾客永远不会被判成打死（例如叉子不能把顾客串起来）。没有 `CustomerStun` 的怪物行为完全不变。
   - `Monster` 需要一个"只闪白和后退、不扣血"的内部方法，和 `TakeHit` 共用代码，不要复制一份。
3. 还手：
   - `MonsterTargeting`：有 `CustomerWander` 的顾客，还手中时用现有的 `ShouldChase` 规则追玩家；玩家在车里、倒地或太远时回去游荡（仍然算还手中）。没还手的顾客一直游荡。
   - 顾客模板加回 `MonsterAttack`（不加 `MonsterTruckRoutine`）。**顾客永远不能攻击餐车**：`MonsterAttack` 里对有 `CustomerWander` 的物体跳过打餐车。
   - `MonsterAttack` 的 `_truckRoutine` 改成 `Awake` 里 `GetComponent`（和 `MonsterTargeting` 现在的写法一样），不再序列化；生成器里相应去掉。原因：生成器会检查所有序列化引用，**有空的就报错、不存场景**。
4. `CustomerTuning` 加：
   - `_hitsToStun` = 3，`Min(1)`，标签"打几下会晕"
   - `_hitSpacing` = 0.2，`Min(0)`，标签"几秒内连着打中只算一下"
5. 新脚本 `Scripts/Combat/CustomerStunView.cs`：晕了以后变灰、压扁（参考 `PlayerDownedView` 的样子，不要倒计时）。颜色和比例是序列化字段。不能被 `Monster` 的闪白或攻击提示的颜色盖掉。
6. `Customer`：晕了的顾客这一步**不能喂**（下一步 e 改成绑在椅子上才能喂）；没晕的和现在一样能喂。喂饱时也要停掉 `MonsterAttack`。
7. `CustomerSpawner`：顾客不会再被打死，删掉它对 `Monster.Died` 的订阅。
8. 生成器 `PrototypeMonsters`：顾客模板加上新组件，接好引用。团子和丧尸模板不变。
9. 新测试 `Tests/EditMode/CustomerStunTests.cs`：第 3 下晕、间隔内连打只算一下、晕后再打不变、只触发一次。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，**序列化引用一个都不能空**
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：不打他就一直游荡；打 1 下后追人、会扑人；玩家躲进车里他就走开，不打车；第 3 下倒地变灰，不动，打不到；进度条继续走，到 0 变丧尸
- [ ] 团子和丧尸仍然扣血、能打死、会追人和打车

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Combat/CustomerStun.cs`、`Scripts/Combat/CustomerStunView.cs`、`Tests/EditMode/CustomerStunTests.cs` | 新增 | |
| `Scripts/Combat/MonsterSkillTarget.cs`、`Scripts/Combat/Monster.cs` | 修改 | 只改第 2 条 |
| `Scripts/Combat/MonsterTargeting.cs`、`Scripts/Combat/MonsterAttack.cs` | 修改 | 只改第 3 条 |
| `Scripts/Combat/Customer.cs`、`Scripts/Combat/CustomerSpawner.cs` | 修改 | 只改第 6、7 条 |
| `Scripts/Data/CustomerTuning.cs` | 修改 | 只加第 4 条 |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 修改 | 只改第 3、8 条 |

场景由 Claude 用生成器更新，不要手改。数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：搬人和椅子（d）、小食 / 主餐（e）、车上丧尸（f）、波次（g）、动物（h）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play，走近粉色顾客打 1 下，他会追着扑你；再打 2 下就倒地变灰。
