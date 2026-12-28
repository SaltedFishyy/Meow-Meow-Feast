## 完成情况
- ✅ Tab 开关菜谱本，不暂停游戏，不拦截鼠标，胜利或失败时自动关闭。
- ✅ 按 T054a 顺序显示菜谱、未发现提示、食材颜色、菜品效果和喜好头像。
- ✅ 新发现、喜好记录和清空时立即刷新，关闭期间无逐帧逻辑。
- ✅ Runtime、Editor、EditMode 三个程序集独立编译通过，零报错、零警告。
- ✅ 新增的 7 个文字测试用例全部通过。
- ✅ 未修改 `Combat Prototype` 场景及已有数值资产。
- ❌ 尚未在 Unity 中验证生成器连续运行三次、完整 EditMode 测试及 Play 模式表现。

## 改动文件
- `Scripts/UI/RecipeBookView.cs` — 新增菜谱本面板。
- `Tests/EditMode/RecipeBookViewTests.cs` — 新增提示及效果文字测试。
- `Input/MMFControls.inputactions` — 新增 Tab 动作。
- `Scripts/Player/PlayerInputReader.cs` — 转发开关事件。
- `Scripts/Run/RecipeBook.cs` — 增加清空通知。
- `Editor/SceneBuild/Prototype/PrototypeRecipes.cs` — 接入面板及序列化引用。
- `Editor/PrototypeSceneBuilder.cs` — 接入生成流程。

## 疑问
无。

## 决定 / 假设
- 沿用现有背包 Canvas、字体、食材颜色和种族头像。
- 使用相对锚点平均分配菜谱格高度，按事件刷新，重新打开时读取最新数值。

## 用户需要在 Unity 里做的事
由 Claude 运行 `MMF → Build Prototype Scene` 三次，检查引用及场景保存，再运行完整 EditMode 和 Play 验收。

## 已知问题 / 未完成
- 16:9、16:10 实际显示效果及关闭时的 GC 尚未在 Unity Profiler 中验证。
- 已有数值资产的工作区改动均保留原状。