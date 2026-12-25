## 完成情况
- ✅ Runtime、Editor、EditMode 三个程序集独立编译通过，零报错、零警告。
- ✅ 实现椅子布局、实心碰撞、就近绑人、无空位时放下。
- ✅ 绑好的顾客不能再扛起，进度继续，移除后释放椅子。
- ✅ 绑定时释放刷怪名额，后续移除不会重复扣减。
- ✅ 实现「按 E 扛起」「按 E 绑上」提示。
- ✅ 四组布局测试独立运行通过。
- ❌ 尚未在 Unity 中执行三次生成、完整 EditMode 测试及 Play 验收。

## 改动文件

以下路径均相对 `Assets/_MMF/`。

- `Scripts/Truck/TruckSeat.cs` — 新增座位及占用状态。
- `Scripts/Truck/TruckSeats.cs` — 新增布局及最近空椅子选择。
- `Scripts/UI/CarryPrompt.cs` — 新增交互提示。
- `Scripts/Data/CarryTuning.cs` — 增加绑人距离和椅子数量。
- `Scripts/Player/PlayerCarry.cs` — 接入绑人及目标筛选。
- `Scripts/Combat/Customer.cs` — 增加落座状态和事件。
- `Scripts/Combat/CustomerSpawner.cs` — 调整名额释放逻辑。
- `Editor/SceneBuild/Prototype/PrototypeSeats.cs` — 新增椅子和提示生成器。
- `Editor/PrototypeSceneBuilder.cs` — 接入生成器。
- `Tests/EditMode/TruckSeatsTests.cs` — 新增选座及布局测试。

## 疑问（需要确认）
- 最小餐车 4×3 的内部只有 3×2 格，默认门宽为 2 格，三个角落椅子都会侵入门洞。当前布局会排除这些冲突位置，因此最小尺寸下没有椅子。需要确认是否允许这种处理。

## 决定 / 假设（仅限技术层面）
- 绑人距离按玩家中心到椅子方形边缘的最短距离计算。
- 提示与实际交互共用目标选择逻辑。
- 复用现有锅台放置碰撞检测和顾客变丧尸流程。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行 `MMF/Build Prototype Scene` 更新场景。
2. 打开 `Prototype.unity`，按 Play。
3. 打晕顾客，按 E 扛进车里，走到棕色椅子旁按 E 绑上。

## 已知问题 / 未完成
- 最小餐车布局存在上述设计冲突。
- Unity 实机验收及完整测试仍待执行。
- 未修改场景、数值资产或 `LocalPackages/`，未提交 Git。