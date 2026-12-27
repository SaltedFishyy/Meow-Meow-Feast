## 完成情况
- ✅ 驾驶座、E 上下座、WASD 驾驶、驾驶期间操作限制、离座刹车及镜头过渡已实现。
- ❌ 编译检查通过，运行时、编辑器、EditMode 测试程序集均无报错、无警告。尚未执行三次场景生成和序列化引用验收。
- ❌ 新增驾驶座布局测试，独立运行的 21 个布局用例全部通过。尚未运行完整 Unity EditMode 测试。
- ❌ 尚未进行虚拟键盘 Play 验收，包括连续上下座、操作恢复、按住 W 离座和倒地复活。
- ✅ `Combat Prototype` 场景文件没有修改。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

| 文件 | 改动 |
|---|---|
| `Scripts/Player/PlayerDriving.cs` | 新增驾驶状态、固定玩家、转向、离座及位置恢复 |
| `Editor/SceneBuild/Prototype/PrototypeDriving.cs` | 新增驾驶座生成、实体碰撞和方向盘占位图 |
| `Scripts/Data/DriveTuning.cs` | 新增交互距离 1、驾驶镜头大小 14 |
| `Scripts/Data/TruckLayoutTuning.cs` | 新增驾驶座默认位置（10，0） |
| `Scripts/Truck/TruckLayout.cs` | 应用驾驶座布局 |
| `Scripts/Truck/TruckLayoutSolver.cs` | 在两个锅台之后分配驾驶座 |
| `Scripts/Player/PlayerInputReader.cs` | 接入驾驶交互和输入切换 |
| `Scripts/Core/FollowCamera.cs` | 接入驾驶镜头及平滑过渡 |
| `Editor/PrototypeSceneBuilder.cs` | 接入驾驶座生成器 |
| `Scripts/UI/CarryPrompt.cs` | 接入驾驶及离座提示 |
| `Scripts/UI/StationView.cs` | 驾驶时隐藏锅的画面，复用现有拖拽取消逻辑 |
| `Tests/EditMode/TruckLayoutTests.cs` | 新增驾驶座布局测试 |
| `Tests/EditMode/TruckDoorTests.cs`、`TruckSeatsTests.cs` | 各修改一处构造函数调用 |

## 疑问（需要确认，没有就写“无”）
- 极小车厢可能在保留出生点和两个锅台后没有驾驶座空格。当前对此情况隐藏驾驶座并输出警告。需要确认是否应提高车厢最小尺寸，或调整家具优先级。

## 决定 / 假设（仅限技术层面）
- 使用现有 `TruckRiders` 带动驾驶员，冻结驾驶员刚体以防止推挤和击退。
- 离座优先恢复上座前相对餐车的位置，位置被占用时寻找最近可站空格。
- 刹车复用 `TruckDrive.SetDirection(Vector2.zero)` 和已有刹车数值。
- 未修改已有数值资产、场景、输入资源及项目设置。

## 用户需要在 Unity 里做的事
1. 由 Claude 连续运行三次 `MMF/Build Prototype Scene`，检查保存及引用。
2. 运行完整 EditMode 测试。
3. 按任务说明进行 Play 验收。

## 已知问题 / 未完成
- Unity 内的完整验收尚未执行。
- 极小车厢无空格时的处理待确认。
- 未实现车外物体推开逻辑，按计划留给 T046c。