## 完成情况
- ✅ 使用 Unity 自带 Roslyn 编译运行时、编辑器及 EditMode 测试程序集，零报错、零警告。
- ❌ 生成器连续运行 3 次及序列化引用检查，待 Claude 在 Unity 验收。
- ❌ 已新增首次触发、两族独立记录、无种族安全处理三项测试，尚未运行 EditMode。
- ❌ 已实现爱心上飘淡出、重复计时、同族图标同步及重开清空，尚未进行 Play 验收。
- ❌ Unity Console 运行时检查待完成。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Run/SpeciesKnowledge.cs` — 新增本局种族记录和首次发现事件。
- `Scripts/UI/CustomerClueView.cs` — 新增爱心动画及已知图标显示。
- `Scripts/Data/SpeciesDefinition.cs` — 增加已知图标字段。
- `Scripts/Data/CustomerTuning.cs` — 增加爱心显示时长，默认 1.5 秒。
- `Editor/SceneBuild/Prototype/PrototypeClues.cs` — 新增三张彩色占位图的生成逻辑及组件接线。
- `Editor/SceneBuild/Prototype/PrototypeSpecies.cs` — 接入肉和菌图标。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 接入场景记录组件及顾客视图。
- `Tests/EditMode/SpeciesKnowledgeTests.cs` — 新增三项测试。

## 疑问（需要确认，没有就写"无"）
- 无。

## 决定 / 假设（仅限技术层面）
- 使用场景组件的非静态 `HashSet` 保存已知种族。
- 爱心和图标挂在进度条下，复用其朝镜头的偏移。
- 通过顾客视图订阅事件，无需修改 `CustomerSpawner.cs`。
- 生成器仅补充缺失的图片及图标引用，保留已有配置。

## 用户需要在 Unity 里做的事
由 Claude 按任务安排执行。
1. 连续运行原型场景生成器 3 次，检查场景保存和序列化引用。
2. 运行 EditMode 测试。
3. 按 T041 验收流程进行 Play 测试并检查 Console。

## 已知问题 / 未完成
- Unity 实机验收尚未执行，暂不能确认实际显示效果、遮挡和测试结果。
- 未手改场景、`.asset`、图片或 `.meta`。已检查改动范围及换行格式，`git diff --check` 通过。