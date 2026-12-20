## 完成情况
- ❌ 运行时、编辑器、EditMode 测试程序集独立编译通过，零报错、零警告。尚未完成场景生成 3 次及 EditMode 测试执行。
- ✅ 路线图默认隐藏，没有接入游戏流程，也没有添加 `Show` 调用。
- ✅ 已实现整张路线图、站点文字与颜色、连线、当前高亮、可选站点悬停高亮及点击事件。
- ✅ 已实现走过的路线和不可达分支变暗，重新 `Show` 时刷新状态。
- ✅ 点击判断使用 `Mouse.current`，不依赖 `EventSystem` 或 `Time.deltaTime`，支持暂停时操作。

## 改动文件
- `Assets/_MMF/Scripts/UI/RouteMapView.cs` — 新增路线图显示、历史记录和鼠标点选组件。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 新增默认隐藏的路线图画面及引用配置。

## 疑问
- 无。

## 决定 / 假设
- 由 `RouteMapView` 按列记录每次 `Show` 的当前站点，换图时清空历史。未修改 `RouteMap` 和现有测试。
- 通过逐列计算可达性判断哪些后续分支需要变暗。
- 沿用 HUD 画布和 `LegacyRuntime.ttf` 字体，路线图排列在失败画面下方。

## 用户需要在 Unity 里做的事
- 运行 `MMF → Build Prototype Scene`，生成包含路线图的场景。
- 这一步正常进入 Play 看不到路线图。T024c 接入后，打赢一站才会显示。

## 已知问题 / 未完成
- 电脑操作工具未获准控制 Unity，因此尚未更新 `Prototype.unity`，也未执行三次场景生成、EditMode 测试和 Play 实机点选验证。
- 上述功能验收勾选表示代码已实现，实际画面和交互仍待 Unity 验证。
- 未修改任何数值资产或游戏流程。