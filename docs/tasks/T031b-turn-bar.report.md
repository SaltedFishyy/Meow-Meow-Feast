## 完成情况

T031b 代码已完成，仅修改指定的 13 个文件。

- ✅ **编译检查**：Runtime、Editor、EditMode 三个程序集独立编译通过，零报错、零警告。
- ❌ **生成器连续运行 3 次**：尚未在 Unity 中验证序列化引用。
- ❌ **EditMode 全量测试**：新增进度测试独立运行 5/5 通过，其余测试待 Unity 验证。
- ❌ **Play 验收**：进度条、原地变丧尸、不重生、失败及 R 重开均已接入，尚未实机验证。
- ✅ **数值配置**：三个新数值均已接入现有数值窗口机制。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

| 文件 | 改动 |
|---|---|
| `Scripts/Combat/CustomerCondition.cs` | 新增独立进度计算和一次性异化事件 |
| `Scripts/Combat/TurnedZombies.cs` | 新增丧尸生成及死亡销毁逻辑 |
| `Scripts/UI/CustomerConditionBar.cs` | 新增紫绿渐变进度条 |
| `Scripts/Combat/Customer.cs` | 接入进度，喂饱后停止下降 |
| `Scripts/Combat/CustomerSpawner.cs` | 接入异化、释放名额及生成丧尸 |
| `Scripts/Data/CustomerTuning.cs` | 增加初始进度和下降速度 |
| `Scripts/Data/MissionTuning.cs` | 增加异化失败数量 |
| `Scripts/Run/RescueGoal.cs` | 增加异化计数及胜负互斥 |
| `Scripts/UI/MissionLabel.cs` | 显示双计数，中间使用全角空格 |
| `Scripts/UI/GameOverScreen.cs` | 接入异化失败事件 |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 接入进度条和丧尸模板，删除旧「饿」图标逻辑 |
| `Tests/EditMode/CustomerConditionTests.cs` | 新增进度测试 |
| `Tests/EditMode/RescueGoalTests.cs` | 增加失败计数及胜负互斥测试 |

## 疑问（需要确认，没有就写"无"）

- 无。

## 决定 / 假设（仅限技术层面）

- `CustomerCondition` 使用纯 C# 类，方便脱离场景测试。
- 丧尸模板复制现有咒化团子，保留定义和掉落，不加入固定重生列表。
- 进度条复用原图标的头顶位置，使用 SpriteRenderer 显示。

## 用户需要在 Unity 里做的事

1. Claude 运行生成器更新 `Prototype.unity`。
2. 打开场景按 Play，等待顾客出现。
3. 在 `MMF → 数值 → 顾客` 调大「每秒往丧尸走多少」，加快试玩。
4. 检查异化计数、丧尸死亡不重生，以及第三个异化后失败、按 R 重开。

## 已知问题 / 未完成

- Unity 内生成器、全量 EditMode 和 Play 验收尚未执行。
- 未修改场景、数值 `.asset`、项目设置或其他范围外文件。现有工作区中的资产改动均已保留。
- 未提交 Git。