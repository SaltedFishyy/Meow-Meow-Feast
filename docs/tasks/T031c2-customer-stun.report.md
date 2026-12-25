## 完成情况
- ✅ 已实现顾客被打才还手、追人扑击、永不攻击餐车。
- ✅ 已实现默认打 3 下永久击晕，0.2 秒内重复命中只计一次，不扣血、忽略流血。
- ✅ 已实现晕倒变灰压扁、停止战斗和碰撞、禁止喂食，保留异化进度。
- ✅ 使用 Unity 自带编译器检查 Runtime、Editor、EditMode 测试程序集，零报错、零警告。
- ✅ 新增的 3 个计数测试均独立运行通过。
- ❌ 尚未在 Unity 内验证生成器连续运行 3 次、完整 EditMode 测试及 Play 模式验收。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Combat/CustomerStun.cs` — 新增，命中计数、还手及永久击晕。
- `Scripts/Combat/CustomerStunView.cs` — 新增，灰色压扁表现。
- `Scripts/Combat/MonsterSkillTarget.cs` — 顾客免伤、忽略流血、防止误判死亡。
- `Scripts/Combat/Monster.cs` — 提取共用的闪白和击退逻辑。
- `Scripts/Combat/MonsterTargeting.cs` — 还手时追人，否则游荡。
- `Scripts/Combat/MonsterAttack.cs` — 禁止顾客打车，改为运行时获取餐车攻击组件。
- `Scripts/Combat/Customer.cs` — 晕倒禁止喂食，喂饱停止攻击；删除不再使用的 `Monster` 属性。
- `Scripts/Combat/CustomerSpawner.cs` — 删除死亡事件订阅和退订。
- `Scripts/Data/CustomerTuning.cs` — 新增两个可调数值。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 接入顾客新组件及引用，删除 `_truckRoutine` 序列化赋值。
- `Tests/EditMode/CustomerStunTests.cs` — 新增 3 个测试。

## 疑问
无。

## 决定 / 假设
- 使用独立的 `Counter` 实现可脱离场景测试的计数规则。
- 击晕后退出武器目标列表，但保留存活标记，避免叉子将晕倒误判为死亡。
- 灰色和压扁比例沿用 `PlayerDownedView` 的默认值。

## 用户需要在 Unity 里做的事
1. 由 Claude 使用生成器更新 `Prototype.unity`。
2. 打开场景按 Play，走近粉色顾客，打 1 下观察追击和扑击。
3. 躲进车里确认顾客走开，再打 2 下确认倒地变灰。
4. 确认晕倒后无法攻击或喂食，进度归零后变成丧尸。

## 已知问题 / 未完成
- 仍需 Unity 内验证夹持中击晕、叉子命中、团子和丧尸行为，以及生成器引用完整性。
- 未修改场景、数值 `.asset`、`LocalPackages/`，未提交 Git。