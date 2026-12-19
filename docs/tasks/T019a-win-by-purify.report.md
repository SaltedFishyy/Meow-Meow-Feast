## 完成情况
- ❌ **编译与场景验收**：Runtime、Editor、EditMode 测试程序集均编译通过，零报错、零警告。尚未完成三次场景生成和全部测试运行。
- ✅ **净化计数**：新增 `Completed` 只触发一次的 EditMode 测试。打死顾客走独立移除路径，不增加进度。
- ✅ **胜利与进度显示**：已实现血条下方的「已净化 0/5」、净化后更新、达标胜利、暂停及 R 重开，待 Play 验证。
- ✅ **失败画面**：保留餐车归零失败逻辑，胜负以先触发的结果为准。
- ✅ **数值配置**：「顾客」组新增「净化几个顾客算赢」，默认 5，最小 1，支持 Play 中实时修改。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Combat/PurifyGoal.cs` — 新增净化计数和胜利判定。
- `Scripts/UI/PurifyProgressLabel.cs` — 新增进度文字显示。
- `Scripts/Combat/CustomerSpawner.cs` — 新增净化事件。
- `Scripts/Data/CustomerTuning.cs` — 新增胜利目标数值。
- `Scripts/UI/GameOverScreen.cs` — 共用胜负遮罩，锁定首次结果。
- `Editor/PrototypeSceneBuilder.cs` — 创建进度组件、文字并绑定引用。
- `Tests/EditMode/PurifyGoalTests.cs` — 新增计数及单次胜利事件测试。

新增脚本的 `.meta` 已由 Unity 自动生成。

## 疑问
无。

## 决定 / 假设
- 使用实例事件传递净化结果。
- 进度文字挂在餐车血条下沿，沿用血条文字的字号和颜色。
- 保留已有 `CustomerTuning.asset`，未覆盖任何数值资产。

## 用户需要在 Unity 里做的事

**请先运行 `MMF → Build Prototype Scene`，再进入 Play。**

1. 确认顶部血条下显示「已净化 0/5」。
2. 煎熟怪肉，右键扔给粉色顾客，确认顾客消失时进度增加。
3. 净化 5 个后确认显示「胜利」，按 R 重开。
4. 在 `MMF → 数值 → 顾客` 将目标改成 1，验证净化一个即可胜利。
5. 验证餐车归零仍显示「失败」。

## 已知问题 / 未完成
- 电脑操作工具拒绝访问 Unity，无法执行场景生成、Test Runner 和 Play 验证。`Prototype.unity` 尚未更新。
- 打死顾客不计数已通过代码路径核对，尚未进行独立自动化测试。
- `git diff --check` 通过，未修改原有数值资产或提交 Git。