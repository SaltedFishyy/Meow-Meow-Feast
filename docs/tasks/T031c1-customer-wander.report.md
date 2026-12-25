## 完成情况
- ✅ Runtime、Editor、EditMode 测试程序集均编译通过，零报错、零警告。
- ❌ 尚未在 Unity 中连续运行生成器 3 次并检查序列化引用。
- ✅ 新增的 4 个游荡选点测试通过，覆盖地图边界、餐车距离和空间不足。
- ❌ 尚未运行完整 EditMode 测试集。
- ✅ 已实现顾客开局生成、随机游荡、绕车、到达停留和受阻换目标，移除追人及攻击行为。
- ✅ 保留喂饭、异化、死亡逻辑，团子和丧尸模板维持原行为。
- ✅ 已添加固定长度的深色进度条底框。
- ❌ Play 模式实际表现尚待验证。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Combat/CustomerWander.cs` — 新增游荡选点及受阻检测。
- `Tests/EditMode/CustomerWanderTests.cs` — 新增选点测试。
- `Scripts/Combat/MonsterTargeting.cs` — 添加顾客游荡分支。
- `Scripts/Combat/Customer.cs` — 删除攻击及餐车节奏相关引用。
- `Scripts/Combat/CustomerSpawner.cs` — 改为开局批量生成、后续按间隔随机生成，删除固定出生点及首次延迟逻辑。
- `Scripts/Data/CustomerTuning.cs` — 更新指定数值字段及标签，删除 `_firstDelay`。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 更新顾客模板，删除固定出生点，添加进度条底框。

## 疑问（需要确认，没有就写"无"）
- 无。

## 决定 / 假设（仅限技术层面）
- 沿用现有绕车算法和受阻检测容差，按当前绕行路点判断是否取得进展。
- 随机选点额外预留顾客碰撞体空间，避免出生时与地图边墙或餐车重叠。
- 使用 Unity 自带编译器进行独立编译，并通过 Mono 执行新增测试。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行 `MMF → Build Prototype Scene` 更新场景。
2. 打开 `Prototype.unity`，按 Play。
3. 检查开局两个粉色顾客的游荡、绕车、停留和深色进度条底框。
4. 靠近顾客，验证不会被追击或攻击，再验证喂饭、变丧尸和团子攻击行为。

## 已知问题 / 未完成
- **现有 `CustomerTuning.asset` 的生成间隔为 10 秒**，已按要求保留。25 秒仅为新建数值资产的默认值。
- 未修改场景、数值资产或其他清单外文件。
- Unity 生成器重复运行、完整 EditMode 测试和 Play 验收尚未执行。