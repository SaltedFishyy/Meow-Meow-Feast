## 完成情况

- ❌ **编译与测试**：Runtime、Editor、EditMode 三个程序集编译通过，无报错无警告。新增 7 个测试用例全部通过。尚未验证生成器连跑 3 次及全量 EditMode 测试。
- ❌ **Build Settings**：生成器已实现 Camp 第 0、Prototype 第 1，尚未实际执行生成。
- ✅ **升级数值**：已加入「营地」组，默认价格为 5、10、20，最高等级随数组长度变化。
- ❌ **营地试玩**：已实现菜单、购买、即时存档、按钮置灰、重置和出发，尚未进行 Play 实测。

## 改动文件

- `Assets/_MMF/Scripts/Camp/CampSave.cs` — 增加四项升级等级。
- `Assets/_MMF/Scripts/Data/CampTuning.cs` — 增加升级价格列表。
- `Assets/_MMF/Scripts/Camp/CampUpgrades.cs` — 新增升级购买规则。
- `Assets/_MMF/Scripts/UI/CampMenu.cs` — 新增营地菜单交互与存档逻辑。
- `Assets/_MMF/Editor/CampSceneBuilder.cs` — 新增场景生成器及 Build Settings 配置。
- `Assets/_MMF/Tests/EditMode/CampUpgradeTests.cs` — 新增 7 个测试用例。

## 疑问

无。

## 决定 / 假设

- 升级规则使用 `IReadOnlyList<int>` 接收价格，方便脱离 Unity 资产测试。
- 编辑器 Play 期间通过检测数值资产变化刷新菜单，避免每帧重绘。
- 保留现有战斗场景及 R 重开逻辑。

## 用户需要在 Unity 里做的事

1. 等待 Unity 完成脚本编译。
2. **运行 `MMF → Build Camp Scene`**，生成营地场景并更新 Build Settings。
3. 打开 Camp，按 Play，检查猫币、升级和重置功能。
4. 点击「出发」，确认进入 Prototype 并能正常游玩。

## 已知问题 / 未完成

电脑操作工具未获准控制 Unity，因此 `Camp.unity` 和 `EditorBuildSettings.asset` 尚未生成或更新。新增测试已通过独立 Mono 环境执行，Unity 内的完整验收仍待完成。

未修改已有数值资产、战斗场景及其生成器，也未提前实现 T027c、T027d。