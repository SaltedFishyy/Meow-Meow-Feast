## 完成情况
- ✅ 剩余份数显示在菜品右下角，白字深色底，剩 1 份也显示，仅在份数变化时更新文字。
- ✅ 每个座位独立显示黄色吃饭进度条和菜品色块，吃完或中断后隐藏。
- ✅ 使用 Unity 工程编译参数验证 Runtime、Editor、EditMode 测试程序集，均无报错、无警告。
- ❌ 生成器连续运行 3 次及序列化引用检查尚未执行。
- ❌ EditMode 测试及四座同时进食的 Play 验收尚未执行。

## 改动文件
均位于 `Assets/_MMF/` 下。

- `Scripts/UI/SeatMealView.cs` — 新增每座吃饭进度显示。
- `Scripts/UI/DiningTableView.cs` — 增加剩余份数显示及缓存。
- `Editor/SceneBuild/Prototype/PrototypeSeats.cs` — 生成份数数字、吃饭进度条及其引用。

## 疑问
无。

## 决定 / 假设
- 直接读取 `DiningTable` 公开状态，不增加玩法数值或修改进食规则。
- 吃饭条跟随现有顾客状态条，沿用其朝镜头方向的偏移。
- 份数使用项目已有的 TextMesh 方案。

## 用户需要在 Unity 里做的事
- 由 Claude 运行场景生成器，连续生成并保存 3 次，检查序列化引用。
- 运行 EditMode 测试，并在 Play 中验证四座同时进食的显示效果。

## 已知问题 / 未完成
- 尚未实机确认数字大小、耳朵遮挡及餐车墙遮挡情况。
- 未修改场景、`.asset`、图片或 `LocalPackages/`。