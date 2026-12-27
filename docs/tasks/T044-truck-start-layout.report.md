## 完成情况
- ✅ 新增「车内布局」数值组，6 个整数的默认值与原布局一致，下次 Play 生效。
- ✅ 实现餐桌、煎锅台、汤锅台依次定位，支持最近合法格、座位四角、出生点保护、门口避让和中文警告。
- ✅ 生成器与 Play 共用布局逻辑，旧定位代码已删除。
- ✅ 使用 Unity 项目编译参数检查三个程序集，零报错、零警告。
- ✅ 独立运行 25 个布局计算测试，全部通过。
- ❌ 尚未验证连续生成三次、场景序列化引用、完整 EditMode 测试和 Play 交互。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

| 文件 | 改动 |
|---|---|
| `Scripts/Data/TruckLayoutTuning.cs` | 新增布局数值 |
| `Scripts/Truck/TruckLayoutSolver.cs` | 新增布局计算 |
| `Scripts/Truck/TruckLayout.cs` | 新增开局摆放和警告 |
| `Scripts/Cooking/CookStation.cs` | 删除旧开局定位及相关引用 |
| `Scripts/Truck/TruckArea.cs` | 删除旧角落定位方法，共用门口判断 |
| `Scripts/Truck/TruckSeats.cs` | 删除旧餐桌定位，接收布局结果 |
| `Editor/PrototypeSceneBuilder.cs` | 接入布局组件及数值资产 |
| `Editor/SceneBuild/Prototype/PrototypeCooking.cs` | 删除煎锅旧定位 |
| `Editor/SceneBuild/Prototype/PrototypeSoup.cs` | 删除汤锅旧定位 |
| `Editor/SceneBuild/Prototype/PrototypeSeats.cs` | 接入统一布局 |
| `Tests/EditMode/TruckLayoutTests.cs` | 新增布局测试 |
| `Tests/EditMode/TruckSeatsTests.cs` | 更新餐桌布局测试 |
| `Tests/EditMode/TruckDoorTests.cs` | 更新开局门口测试 |

## 疑问
- 无。

## 决定 / 假设
- 最近格按欧氏距离平方比较，等距时按从上到下、从左到右的顺序选择。
- 两个锅台通过 Transform 引用接入布局组件。
- 保留原有座位顺序和座位数量控制。

## 用户需要在 Unity 里做的事
按任务分工，由 Claude 执行：

1. 连续运行三次 `MMF → Build Prototype Scene`，检查场景保存及序列化引用。
2. 运行完整 EditMode 测试。
3. 在 `MMF → 数值 → 车内布局` 修改坐标，重新 Play，验证布局、警告、搬锅台、上菜和绑人。

## 已知问题 / 未完成
- 独立测试通过的 25 个用例未覆盖需要 Unity 引擎实例化的测试。
- 尚未实机确认默认画面及 Play 交互。
- 未手改场景、`.asset`、`TruckTuning` 或 `LocalPackages/`，未提交 Git。