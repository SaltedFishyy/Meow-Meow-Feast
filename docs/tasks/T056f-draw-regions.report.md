## 完成情况
- ❌ 三个程序集编译通过，无报错、无警告。8 个几何测试全部通过，完整 EditMode 测试尚未运行。
- ✅ 实现地图编辑、拖动预览、加删点、切换种类、加删区域、撤销与自动保存。编辑目标为 `WorldLayout.asset`。
- ✅ 实现窗口关闭时取消拖动、解除事件订阅。未修改家具编辑器。
- ✅ 未修改数值窗口、Combat Prototype 场景或生成器。编辑器代码不进入游戏构建。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Editor/WorldLayoutWindow.cs` — 新增中文画地图窗口。
- `Editor/WorldLayoutEditing.cs` — 新增场景绘制、拾取、拖动和无效形状红色预览。
- `Editor/WorldLayoutEdits.cs` — 新增数据编辑、验证、撤销及保存。
- `Scripts/Core/WorldZones.cs` — 增加编辑器重新读取入口。
- `Scripts/Core/RegionGround.cs` — 增加地面刷新入口。
- `Scripts/Core/RegionShape.cs` — 修复共线顶点的三角剖分。
- `Tests/EditMode/RegionShapeTests.cs` — 补充共线、细长及双向轮廓测试。
- `Tests/EditMode/WorldLayoutEditsTests.cs` — 新增临时地图编辑和撤销测试。
- `Tests/EditMode/MMF.Tests.EditMode.asmdef` — 引用编辑器程序集。

## 疑问
- 区域列表中「大 / 小」的面积分界尚未指定。目前直接显示实际面积，未自行设置分界值。

## 决定 / 假设
- 拖动期间使用临时轮廓，松手验证通过后才写入资产。
- 复用现有生成器保护地图数据的逻辑。
- 重新读取入口采用 `UNITY_EDITOR` 条件编译。

## 用户需要在 Unity 里做的事
- 等待 Unity 导入脚本，打开 Prototype 场景，点击 **MMF → 画地图**。
- 在 Test Runner 中运行完整 EditMode 测试。

## 已知问题 / 未完成
- 电脑操作工具拒绝访问 Unity 窗口，无法实测鼠标交互、场景脏标记及完整撤销流程。
- 自动保存和地面刷新对撤销、重做的监听仅在画地图窗口开启期间生效。
- 未修改真实 `.asset`、场景或项目设置，未提交 Git。