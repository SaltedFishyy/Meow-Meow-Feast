## 完成情况
- ✅ 运行时、编辑器、EditMode 测试程序集独立编译通过，零报错、零警告。
- ❌ 生成器连续运行 3 次及序列化引用检查，待 Unity 验证。
- ❌ EditMode 测试已编译，尚未实际运行。
- ✅ 已实现左下角汤锅台、碰撞、搬运及开局位置计算。
- ✅ 已接入世界画面、右侧面板和最近锅台选择。
- ✅ 已接入食材拖放、E 放入、画圈搅拌、菜名及进度显示。
- ✅ 已接入冒烟、闪红、焦土及无效放入提示。
- ✅ 已实现离开或搬运期间继续煮汤，保留煎锅原有操作逻辑。
- ❌ Play 实测及 Console 检查待 Unity 验证。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

| 文件 | 改动 |
|---|---|
| `Scripts/Cooking/SoupPot.cs` | 新增，驱动汤锅模型及内容标记 |
| `Scripts/UI/SoupPotView.cs` | 新增，汤锅画面及烹饪提示 |
| `Scripts/UI/SoupDragInput.cs` | 新增，画圈搅拌及拖放交互 |
| `Editor/SceneBuild/Prototype/PrototypeSoup.cs` | 新增，生成汤锅台及两个画面 |
| `Scripts/Cooking/CookStation.cs` | 增加序列化开局位置 |
| `Scripts/Truck/TruckArea.cs` | 共用左侧格子计算 |
| `Scripts/UI/StationView.cs` | 接收共用冒烟逻辑 |
| `Scripts/UI/PanCookingView.cs` | 移除已迁移的冒烟逻辑 |
| `Scripts/UI/StationDragInput.cs` | 增加拖放结束通知 |
| `Editor/SceneBuild/Prototype/PrototypeCooking.cs` | 提取共用锅台及画面生成方法 |
| `Editor/PrototypeSceneBuilder.cs` | 调用汤锅生成步骤 |

## 疑问

无。

## 决定 / 假设
- 使用有方向的角速度进行 0.2 秒指数平滑，再计算搅拌力度。
- 鼠标快速横穿锅心时也排除该段运动，减少误判。
- 沿用现有 `SoupPotModel` 和 `SoupTuning`，未修改玩法数值。
- 使用 Unity 现有编译响应文件进行独立编译，未启动 Unity batchmode。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行 `MMF → Build Prototype Scene` 更新场景和资产。
2. 打开 `Prototype.unity`，按 Play。
3. 走到车内左下角，拖入一块肉和一个蘑菇。
4. 按住鼠标画圈搅拌，煮好后将肉菇汤拖回背包。
5. 到桌边按 E 上菜。

## 已知问题 / 未完成

尚未实际运行 Unity 生成器、EditMode 测试及 Play 验收，不能确认场景引用、烹饪耗时和上菜效果的运行结果。

未修改场景、`.asset`、`LocalPackages/` 或已有序列化字段名。`git diff --check` 通过。