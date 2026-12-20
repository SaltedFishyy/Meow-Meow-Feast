## 完成情况
- ❌ 编译检查通过，运行时、编辑器、测试程序集均无报错、无警告。尚未在 Unity 中连续生成场景 3 次及运行 EditMode 测试。
- ✅ 已添加「营地」数值组，默认奖励为 1、3、2。
- ✅ 已实现本局猫币显示、净化奖励、普通站奖励和难站额外奖励，待 Play 实测。
- ✅ 已实现失败、通关时累计存档及防重复结算，包含最后一站奖励，待 Play 实测。

## 改动文件
- `Assets/_MMF/Scripts/Data/CampTuning.cs` — 新增营地数值配置。
- `Assets/_MMF/Scripts/Camp/CampSave.cs` — 新增 JSON 存档、坏档容错及临时文件替换。
- `Assets/_MMF/Scripts/Camp/RunCoins.cs` — 新增本局奖励计算与结算。
- `Assets/_MMF/Scripts/UI/CoinLabel.cs` — 新增猫币显示。
- `Assets/_MMF/Tests/EditMode/CampSaveTests.cs` — 新增存档读写、覆盖、缺失及损坏测试。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 添加数值资产创建、组件引用和顶部文字生成逻辑，保留原换行符。

## 疑问
- 无。

## 决定 / 假设
- 使用 `[DefaultExecutionOrder(-100)]` 让 `RunCoins` 提前订阅事件，保证最后一次净化和最后一站奖励均在通关结算前入账。
- 使用 `File.Replace` 替换已有存档，首次保存使用 `File.Move`。
- 存档写入失败时记录警告，避免中断其他游戏结束事件。

## 用户需要在 Unity 里做的事
1. 等待 Unity 完成脚本导入，连续运行 `MMF → Build Prototype Scene` 3 次。
2. 打开 `MMF → 数值`，确认「营地」组有三个数值。
3. 运行 EditMode 测试。
4. 按 Play，确认开局显示「猫币 0」。默认数值下，普通站打完累计获得 **8 枚**，难站打完累计获得 **11 枚**。
5. 分别测试失败和通关，检查 `Application.persistentDataPath/camp.json` 是否正确累加。

## 已知问题 / 未完成
- 尚未运行 Unity 场景生成器，因此 `CampTuning.asset` 和 `Prototype.unity` 等待生成器创建或更新。
- 尚未完成 Unity 内的场景引用、EditMode 测试及实际试玩验收。
- 未修改已有数值资产，未涉及营地场景、升级、结算画面或回营地功能。