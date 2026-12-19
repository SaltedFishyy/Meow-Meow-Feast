# T019a — 一局能赢：净化够顾客就胜利，顶部显示进度

> 给 Codex：先读 `AGENTS.md`（尤其是 "Tunable gameplay values (数值)"），再读本说明书和 `docs/GDD.md` §5.1、§5.7、§5.9、§5.10。

## 现状
- 顾客：`MMF.Combat.CustomerSpawner` 生成顾客；顾客吃到熟食后 `Customer.Purified` 在渐白结束时触发，生成器收到后把顾客删掉。被打死走 `Monster.Died`，也被删掉。
- 失败：`MMF.UI.GameOverScreen` 订阅 `TruckHealth.Destroyed` → `Time.timeScale = 0`、关玩家输入、显示遮罩（标题 "失败" + "按 R 重新开始"），按 R 重载场景。遮罩由生成器 `CreateGameOverScreen` 建，标题是名为 "Defeat" 的 `Text`。
- 顶部中间：餐车血条 `MMF.UI.TruckHealthBar`（生成器 `CreateTruckHealthBar`）。

## 目标（GDD §5.1、§5.9、§5.10，用户 2026-12-18 确认）
1. **计数**：每净化（`Purified`）1 个顾客，进度 +1。被打死的顾客**不算**。
2. **胜利**：进度达到"净化几个顾客算赢"（新数值，默认 **5** 🟡）→ 胜利。没有时间限制。
3. **胜利画面**：和失败一样——游戏停住、关玩家输入、显示同一个遮罩，标题写 **"胜利"**，下面照旧 "按 R 重新开始"，按 R 整局重开。失败时标题照旧 "失败"。先触发的那个算数，之后另一个不再改画面（例如胜利后不会再变成失败）。
4. **进度显示**：顶部餐车血条**正下方**，居中一行文字 **"已净化 3/5"**，开局显示 "已净化 0/5"，每次净化立刻更新。字的大小、颜色和餐车血条的字一致（白色），排版像素写成序列化字段即可。
5. **新数值**：`CustomerTuning`（数值窗口"顾客"组）加 `_purifyGoal`，中文名"净化几个顾客算赢"，默认 5，最小 1。已有的 `CustomerTuning.asset` 不覆盖（缺字段时用默认值 5）。

## 结构建议
- 新脚本管"一局的进度和胜利"（例如 `MMF.Combat.PurifyGoal` 或放在你觉得合适的命名空间），对外提供：当前数、目标数、`Changed` 事件、`Completed` 事件。它通过 `CustomerSpawner` 知道有顾客被净化——给 `CustomerSpawner` 加一个最小的事件（例如 `CustomerPurified`），在它处理 `Purified` 时触发（被打死时不触发）。不要用静态事件。
- 进度文字用新的 UI 脚本（例如 `MMF.UI.PurifyProgressLabel`）。
- `GameOverScreen` 改成"赢或输都显示"：再订阅进度脚本的 `Completed`，按结果设置标题文字（需要一个标题 `Text` 引用）。只改需要的部分，按 R 重开的逻辑不变。
- 生成器：建进度脚本、进度文字（挂在 HUD 画布上、餐车血条下面）、给 `GameOverScreen` 填新引用。

## 这次不做（留给 T019b）
- 结算统计（用时、净化数、打倒团子数、打死顾客数、餐车剩余血量）
- 金币、星级、难度变化（用户说不做）

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，引用都不为空；全部 EditMode 测试通过
- [ ] 加 EditMode 测试：计数到目标时 `Completed` 只触发一次；被打死的顾客不计数（能用纯 C# 逻辑测的就测，测不了的写在回报里）
- [ ] Play：顶部血条下有 "已净化 0/5"；扔熟食喂饱顾客，顾客消失时变成 1/5……；够 5 个时游戏停住，显示 "胜利 / 按 R 重新开始"；按 R 重开后回到 0/5
- [ ] 餐车血 0 时照旧显示 "失败"
- [ ] 数值窗口"顾客"组多了"净化几个顾客算赢"，改成 1 后下一次净化就赢

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| 进度 / 胜利脚本（例如 `Assets/_MMF/Scripts/Combat/PurifyGoal.cs`） | 新增 | 计数、目标、事件 |
| `Assets/_MMF/Scripts/UI/PurifyProgressLabel.cs`（名字可改） | 新增 | 显示 "已净化 x/y" |
| `Assets/_MMF/Scripts/Combat/CustomerSpawner.cs` | 修改 | 只加净化事件 |
| `Assets/_MMF/Scripts/Data/CustomerTuning.cs` | 修改 | 只加 `_purifyGoal` |
| `Assets/_MMF/Scripts/UI/GameOverScreen.cs` | 修改 | 也在胜利时显示，按结果设标题 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只改 HUD / 结束画面 / 顾客生成器相关的部分 |
| `Assets/_MMF/Tests/EditMode/` 下新测试文件 | 新增 | 计数和胜利 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不改玩法、其他数值；`Update` 里不要 `Find`、`GetComponent`、分配垃圾（文字只在数变化时更新）
- 有不清楚的地方写进回报的"疑问"，不要自己决定

## 给用户的试玩步骤
1. Play：顶部血条下面是 "已净化 0/5"。
2. 打团子拿肉 → 进车煎熟 → 出车右键扔给粉色顾客；顾客消失时进度 +1。
3. 净化 5 个：游戏停住，显示 "胜利"，按 R 重开。
4. `MMF → 数值` →"顾客"：可以改"净化几个顾客算赢"。
