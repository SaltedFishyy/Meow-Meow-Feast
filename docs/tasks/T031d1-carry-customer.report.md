## 完成情况
- ✅ 运行时、编辑器及测试程序集使用 Unity 生成的编译参数检查通过，无报错、无警告。
- ❌ 生成器连续运行 3 次及序列化引用检查，尚未在 Unity 中验证。
- ❌ 已新增 3 个 EditMode 测试，尚未运行测试套件。
- ✅ 已实现 E 扛起、减速、禁止攻击及投掷、进车放下和再次扛起。
- ✅ 仅选择范围内最近的晕倒顾客，未命中时保留原有 E 键交互。
- ✅ 已实现玩家倒地时自动放下、恢复速度。
- ✅ 已接入顾客异化时自动清空搬运状态，保留原有丧尸生成和计数逻辑。

以上玩法均已完成代码实现，实际 Play 验收待进行。

## 改动文件

均位于 `Assets/_MMF/` 下。

| 文件 | 改动 |
|---|---|
| `Scripts/Data/CarryTuning.cs` | 新增搬人数值组 |
| `Scripts/Player/PlayerCarry.cs` | 新增扛起、放下及状态管理 |
| `Scripts/Combat/Customer.cs` | 增加跟随玩家和头顶显示 |
| `Scripts/Combat/CustomerStun.cs` | 维护晕倒顾客活动列表 |
| `Scripts/Player/PlayerMovement.cs` | 独立搬运倍率及冲刺限制 |
| `Scripts/Player/PlayerInteractor.cs` | 限制丢弃和搬锅台 |
| `Scripts/Player/PlayerInputReader.cs` | E 键优先处理搬人 |
| `Editor/SceneBuild/Prototype/PrototypePlayer.cs` | 添加组件并绑定数值资产 |
| `Tests/EditMode/PlayerCarryTests.cs` | 新增最近目标、范围及倍率测试 |

## 疑问
无。

## 决定 / 假设
- 已确认数值组顺序号 15 未被占用。
- 抬高顾客身体和进度条共用的显示节点，影子及物体根节点保留在地面。
- 扛起时取消已有投掷蓄力，避免松键后仍能扔出物品。
- 搬运倍率实时读取数值资产，独立于推挤和升级倍率。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行生成器更新场景。
2. 打开 `Prototype.unity`，按 Play。
3. 打 3 下打晕粉色顾客，站到旁边按 E 扛起，走进车里再按 E 放下。
4. 测试倒地、异化及再次扛起。

## 已知问题 / 未完成
- 尚未执行 Unity 场景生成、EditMode 全套测试及 Play 试玩。
- `git diff --check` 已通过。
- 未修改场景、数值 `.asset`、`LocalPackages/` 或清单之外的文件。未提交 Git。