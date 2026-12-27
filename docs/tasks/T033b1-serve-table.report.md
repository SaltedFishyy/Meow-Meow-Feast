## 完成情况

- ❌ 编译与生成器：Runtime、Editor、EditMode 三个程序集均编译通过，零报错、零警告。生成器连续运行 3 次及引用检查尚未实测。
- ❌ EditMode：新增 5 个测试，编译通过，尚未在 Unity Test Runner 中执行。
- ✅ 整桌上菜：每位在座顾客分别获得效果，背包只扣一份，默认占用 4 秒。
- ✅ 晚入座的顾客不会吃到之前的菜。
- ✅ 煎蘑菇沿用 `Customer.TryFeed`，每人的停顿和减半独立计算。
- ✅ 无人能吃、桌子占用、生肉及焦土的失败反馈已接入，武器和空格子不触发餐桌失败提示。
- ✅ 保留扛人、坐下、采集、入锅及右键扔着喂的原有逻辑。

以上玩法已完成代码实现，尚未进行 Play 验证。

## 改动文件

均位于 `Assets/_MMF/` 下。

| 文件 | 改动 |
|---|---|
| `Scripts/Data/DiningTuning.cs` | 新增餐桌数值组 18，默认 4 秒、1 格 |
| `Scripts/Truck/DiningTable.cs` | 新增整桌喂饭、占用计时及进度接口 |
| `Scripts/Player/PlayerServe.cs` | 新增上菜判断和失败反馈 |
| `Scripts/Truck/TruckSeat.cs` | 公开当前顾客 |
| `Scripts/Truck/TruckSeats.cs` | 共用边缘距离判断，提供无复制座位遍历 |
| `Scripts/Player/PlayerInputReader.cs` | 接入 E 键优先级 |
| `Editor/SceneBuild/Prototype/PrototypeSeats.cs` | 添加组件、数值资产加载及引用接线 |
| `Tests/EditMode/DiningTableTests.cs` | 新增 5 个测试 |

## 疑问

无。

## 决定 / 假设

- 使用上菜时间和实时数值计算占用进度，Play 中修改吃饭秒数立即生效。
- 复用 `PlayerInteractor.CanDrop` 判断是否扛人或举锅台。
- 生成器复用已有锅台引用，无需修改 `PrototypeSceneBuilder.cs`。
- 未修改场景、已有数值资产及 `LocalPackages/`。

## 用户需要在 Unity 里做的事

1. 由 Claude 运行 `MMF → Build Prototype Scene` 更新场景，并连续运行三次检查生成结果。
2. 打开 Test Runner，执行 EditMode 测试。
3. 打开 `Prototype.unity`，按 Play，绑好两个顾客，煎一块肉，选中后站在桌边按 E。
4. 检查两人进度各增加 40、背包只少一份，以及 4 秒内重复上菜的失败反馈。

## 已知问题 / 未完成

- 尚未执行 Unity 场景生成、EditMode 测试及 Play 实测。
- 桌上菜品显示、进度条、上菜提示和移除扔着喂按计划留给 b2。