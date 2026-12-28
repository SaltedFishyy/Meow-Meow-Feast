## 完成情况
- ✅ Runtime、Editor、EditMode 三个程序集使用 Unity 自带编译器编译通过，零报错、零警告。
- ❌ 生成器连续运行 3 次及序列化引用检查尚未执行。未修改已有数值。
- ✅ 新增排队显示、结束清空两项测试，独立运行均通过。
- ❌ 完整 EditMode 测试及 Play 验收尚未执行。
- ✅ 已实现首次发现提示、连续排队、结束清空、菜谱格高亮 0.5 秒。提示位于波次文字下方，不拦截鼠标。
- ✅ 未改动 `Combat Prototype` 场景，没有遗留被替换的旧逻辑。

## 改动文件
均位于 `Assets/_MMF/` 下。

- `Scripts/UI/RecipeNotice.cs` — 新增发现提示、计时与排队逻辑。
- `Tests/EditMode/RecipeNoticeTests.cs` — 新增两项测试。
- `Scripts/UI/RecipeBookView.cs` — 增加新发现菜谱格渐隐高亮。
- `Editor/SceneBuild/Prototype/PrototypeRecipes.cs` — 接入提示组件及序列化引用。

## 疑问
无。

## 决定 / 假设
- 复用 `RecipeBook.Discovered` 事件和 `NoticeSeconds` 数值，沿用已有永久保存机制。
- 提示挂在波次文字下方，随现有 HUD 布局定位。
- 保留原文件换行符和 BOM 状态。

## 用户需要在 Unity 里做的事
- 由 Claude 按分工连续运行生成器 3 次，检查场景保存和序列化引用。
- 运行完整 EditMode 测试，并在 Play 中验证首次发现、重复制作、波次同时提示及跨局保存。

## 已知问题 / 未完成
- 尚未通过 Unity Editor 实际验证场景、画面布局和完整测试结果。
- 工作区原有的 `.asset` 修改均已保留，未触碰。