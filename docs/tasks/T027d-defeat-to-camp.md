# T027d — 输了按 R 回营地；结算显示本局猫币

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.13（流程第 3、4 条）。
> "营地"第 4 步（共 4 步）。已完成：T027a `MMF.Camp.RunCoins`（`Earned`、失败 / 通关时存档）、T027b 营地场景 `Camp`（Build Settings 第 0 个）、T027c 升级生效。**这次只做 d。**

## 目标
1. 结算画面（`GameOverScreen`）：
   - **失败**：标题"失败"，下面加一行"**本局获得 猫币 x**"（x = `RunCoins.Earned`），提示改成"**按 R 回营地**"；按 R → 加载 `Camp` 场景。
   - **通关**：标题"通关"，同样显示"本局获得 猫币 x"，提示"**按 R 重新开始**"；按 R → 和现在一样重新加载战斗场景（先不回营地，用户决定）。
2. 加载营地前恢复 `Time.timeScale = 1`（现在 `OnDestroy` 里已经有，确认换场景时也生效）。
3. 本局猫币那一行显示的是结算时的数（`RunCoins` 在结算时已经存档，`GameOverScreen` 只读 `Earned`，不再存档）。注意 `RunCoins` 和 `GameOverScreen` 都订阅 `TruckHealth.Destroyed` / `RunCompleted`，显示的数要是加完最后一站奖励后的数（`RunCoins` 是 `DefaultExecutionOrder(-100)`，先订阅先执行）。

## 要做的事
1. `Assets/_MMF/Scripts/UI/GameOverScreen.cs`：加 `RunCoins` 引用、`Text _coins`、`Text _hint` 引用；`Show` 时填三行文字；`Restart` 时失败 → `SceneManager.LoadSceneAsync("Camp")`，通关 → 原来的重新加载。
2. 生成器 `PrototypeSceneBuilder.cs` 的 `CreateGameOverScreen`：在标题和提示之间加 "Run Coins" 文字（字号比提示小一点或一样，居中），把 `RunCoins`、新文字、提示文字的引用填好（需要的话给 `CreateGameOverScreen` 多传一个 `RunCoins` 参数）。只改这一段和调用它的那一行。

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，序列化引用都不为空；全部 EditMode 测试通过（除了已知 3 个队友叉子测试）
- [ ] Play：餐车被打爆 → "失败 / 本局获得 猫币 x / 按 R 回营地"；按 R → 进营地，营地里的猫币多了 x
- [ ] 3 站通关 → "通关 / 本局获得 猫币 x / 按 R 重新开始"；按 R → 重新开始战斗场景
- [ ] 从营地"出发" → 输 → 回营地 → 升级 → 再出发，整圈能走通，没有报错，游戏不会停在 timeScale 0

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/UI/GameOverScreen.cs` | 修改 | 猫币一行、提示文字、失败回营地 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只改 `CreateGameOverScreen` 和调用它的地方 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`ProjectSettings/`、`Packages/`、`Assets/_MMF/Data/`、营地场景
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Camp.unity` 按 Play → 出发 → 打一局输掉 → 看到"本局获得 猫币 x" → 按 R 回营地 → 猫币变多 → 升级 → 再出发。
