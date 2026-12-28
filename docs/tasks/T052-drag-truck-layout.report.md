## 完成情况
- ❌ 编译无报错、无警告。现有场景的布局引用均非空，尚未运行生成器三次验证。
- ❌ 已新增 12 个 EditMode 测试用例，测试程序集编译通过，尚未实际运行。
- ❌ 已实现四种家具拖动、格子吸附、非法位置红色提示、自动挪位、防挤位、数值存盘、撤销重做及双向同步，待 Unity 实操验收。
- ❌ 已避免在打开场景、选中家具和重新编译时写入布局，待 Unity 验证修改标记。
- ✅ 编辑功能限定在 Editor，未修改 `Combat Prototype`、场景或数值资产。

## 改动文件
- `Editor/TruckLayoutEditing.cs` — 新增场景拖动、预览、同步和撤销处理。
- `Tests/EditMode/TruckLayoutEditingTests.cs` — 新增布局编辑测试。
- `Scripts/Truck/TruckLayout.cs` — 提供编辑器读取布局引用的接口。
- `Scripts/Truck/TruckLayoutSolver.cs` — 增加坐标换算、合法判断和最近合法格查询。
- `Scripts/Data/TruckLayoutTuning.cs` — 更新八个数值标签。
- `Editor/TuningWindow.cs` — 数值保存后通知场景同步。

## 疑问
- 无。

## 决定 / 假设
- 使用 Unity 的 `PositionHandle` 接管家具的 W 移动工具。
- 通过原求解器复算布局，拒绝会改变其他家具位置的候选格。
- 红色提示使用 Scene 视图临时绘制，不修改家具材质。
- 保留原文件的 LF 换行及无 BOM 编码。

## 用户需要在 Unity 里做的事
- 由 Claude 按计划运行生成器三次并保存场景。
- 运行全部 EditMode 测试。
- 在 Prototype 场景验证拖动、撤销重做、数值同步、Play 位置及重新打开场景后的修改标记。

## 已知问题 / 未完成
- 已使用 Unity 自带 Roslyn 和项目编译参数验证三个程序集，`git diff --check` 通过。
- 未启动 Unity batchmode，尚未完成实际编辑器交互和测试验收。