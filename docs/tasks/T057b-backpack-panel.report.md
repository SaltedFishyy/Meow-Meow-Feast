## 完成情况
- ✅ 新增左下角手上格子、3 × 3 背包和右侧菜谱本。
- ✅ 实现 Tab 开关、锅旁自动打开、手动关闭抑制、结算锁定及倒地查看。
- ✅ 接入锅与背包之间的拖放、手上格子接收和面板鼠标拦截。
- ✅ Runtime、Editor、EditMode 三个程序集独立编译通过，无报错、无警告。
- ✅ 新增 10 个纯 C# 状态测试，全部通过。
- ❌ 尚未执行完整 Unity EditMode 测试及连续三次场景生成验证。
- ❌ 镜头、地图边缘和锅画面保留原有定位计算，尚未实机验证。
- ❌ 未执行 Profiler 验证。`Combat Prototype` 场景文件未修改。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/UI/BackpackGrid.cs` — 新增背包网格及鼠标命中判断。
- `Scripts/UI/HeldSlotView.cs` — 新增手上格子及共用格子显示。
- `Scripts/UI/BackpackPanel.cs` — 新增面板控制。
- `Scripts/UI/BackpackPanelState.cs` — 新增纯 C# 开关状态类。
- `Scripts/UI/BackpackBarFade.cs` → `HeldSlotFade.cs` — 连同 `.meta` 改名，保留 GUID。
- `Scripts/UI/RecipeBookView.cs` — 移除独立 Tab 控制，调整位置。
- `Scripts/UI/StationDragInput.cs` — 接入新格子和手上格子。
- `Scripts/Player/PlayerInputReader.cs` — 修改事件、面板输入拦截和倒地 Tab 输入。
- `Editor/SceneBuild/Prototype/PrototypeHud.cs` — 生成新界面。
- `Editor/SceneBuild/Prototype/PrototypeCooking.cs` — 接入新网格。
- `Tests/EditMode/BackpackPanelStateTests.cs` — 新增状态测试。

## 疑问（需要确认）

- **旧 `BackpackBar` 的删除与 Combat Prototype 的兼容性冲突。** 检查发现两个场景都直接引用旧脚本 GUID。删除其 `.meta` 会导致 Combat Prototype 出现 Missing Script。是否允许保留旧脚本供 Combat Prototype 使用，或者迁移 GUID 并处理兼容？目前暂时保留旧脚本及其 `.meta`。

## 决定 / 假设（仅限技术层面）

- 手上格子保留原来的 `(20, 20)` 位置、`110 × 72` 尺寸及 `0.78` 缩放。
- 继续使用原有 Tab Input Action，避免修改输入资产。
- 背包格子初始化时一次创建，内容和选中状态通过事件刷新。
- 为保护 Combat Prototype，暂时保留旧栏的拖放兼容分支。

## 用户需要在 Unity 里做的事

1. 连续运行三次 `MMF → Build Prototype Scene`。
2. 运行完整 EditMode 测试。
3. 在 16:9、16:10 下验证界面、拖放、镜头和锅画面。
4. 使用 Profiler 检查静止状态的 GC Alloc。

## 已知问题 / 未完成

- `BackpackBar.cs` 及 `.meta` 尚未删除，等待上述冲突确认。
- 独立编译和新增测试已通过，Unity 实机场景验收仍未完成。
- 未修改任何场景、`.asset`、输入资产或项目设置。