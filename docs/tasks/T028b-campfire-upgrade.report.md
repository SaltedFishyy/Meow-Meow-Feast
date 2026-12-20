## 完成情况
- ✅ Runtime、Editor、EditMode 测试程序集均编译通过，无报错、无警告。
- ❌ 尚未在 Unity 中连续生成场景 3 次、检查序列化引用及运行 EditMode 测试。
- ✅ 已添加「营地互动距离（格）」，默认 1 格，支持实时调整。
- ✅ 已实现篝火距离提示、E 开关面板、Esc 关闭、禁止移动和冲刺、左上角猫币常显及即时刷新。
- ✅ 已保留出发按钮，缩小重置按钮并移到面板右下角。
- ❌ Play 模式及 Console 验收待完成。

## 改动文件
- `Assets/_MMF/Scripts/Data/CampTuning.cs` — 新增互动距离。
- `Assets/_MMF/Scripts/Camp/CampStation.cs` — 新增通用互动站点及提示控制。
- `Assets/_MMF/Scripts/Camp/CampPlayerInput.cs` — 接入 E、Esc 和面板移动限制。
- `Assets/_MMF/Scripts/UI/CampMenu.cs` — 增加面板开关及篝火事件订阅。
- `Assets/_MMF/Editor/CampSceneBuilder.cs` — 添加篝火提示、面板布局、猫币定位及引用配置。

## 疑问（需要确认，没有就写"无"）
- 无。

## 决定 / 假设（仅限技术层面）
- 复用 `PlayerMovement.SetBlocked()`，立即取消冲刺并清零移动速度。关闭面板时重新读取当前方向输入。
- 使用 Unity 自带 Roslyn 和项目现有编译参数进行独立编译检查。

## 用户需要在 Unity 里做的事
1. **运行 `MMF/Build Camp Scene`**，重新生成营地场景。
2. 打开 `Camp.unity`，按 Play。
3. 走近篝火，按 E 升级，按 E 或 Esc 关闭，检查猫币及出发按钮。

## 已知问题 / 未完成
- 电脑操作工具未获准访问 Unity，因此尚未更新 `Camp.unity`，也未完成编辑器内验收。**首次试玩前必须重新生成场景。**
- 未修改现有调参资产、输入配置、战斗场景或餐车互动逻辑。