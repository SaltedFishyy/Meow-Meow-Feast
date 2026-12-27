## 完成情况
- ❌ 编译与生成器验收部分完成。使用 Unity 项目编译参数独立编译 Runtime、Editor、EditMode 测试程序集，均为零报错、零警告。生成器尚未运行三次。
- ❌ EditMode 测试程序集编译通过，尚未实际运行测试。
- ❌ 煎锅原有操作逻辑已保留，尚未在 Unity Play 模式逐项验证。
- ✅ 两个抽象基类已拆出，煎锅子类只保留专属逻辑。
- ✅ 静态检查确认原有 30 个序列化字段名称全部保留，两个现有场景中的对应字段均存在，未发现空引用。

## 改动文件
- `Scripts/UI/StationView.cs` — 新增，共用画面、可见性判断和世界空间布局。
- `Scripts/UI/StationDragInput.cs` — 新增，共用拖放、图标、取消和放入逻辑。
- `Scripts/UI/PanCookingView.cs` — 继承基类，保留煎锅专属显示和动画。
- `Scripts/UI/PanDragInput.cs` — 继承基类，保留划动翻面及成品入包逻辑。
- `Scripts/Player/PlayerInputReader.cs` — 删除 `_panDrag`，改为缓存全部料理台拖放组件并分发输入。
- `Editor/SceneBuild/Prototype/PrototypeCooking.cs` — 删除 `_panDrag` 引用赋值。

## 疑问
无。

## 决定 / 假设
- 在 `Awake` 缓存场景中的料理台，通过玩家父子关系判断举起状态，否则使用 `NearestInRange`。
- 保留原序列化字段名称、执行顺序、换行符和 BOM。
- 未修改场景、`.asset`、`LocalPackages/` 或玩法数值。

## 用户需要在 Unity 里做的事
由 Claude 按原分工运行生成器三次，检查场景保存及引用，运行 EditMode 测试和煎锅操作回归。

## 已知问题 / 未完成
- Unity 编辑器内的生成器、测试及实际操作验收仍待完成。
- 料理台列表在 `Awake` 缓存，未覆盖运行时动态新增料理台的情况。当前任务没有动态生成料理台的需求。