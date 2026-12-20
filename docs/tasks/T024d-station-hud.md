# T024d — "第 2/3 站"显示 + 过站清掉地上的掉落物

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.12（"过站时带什么走""界面"）。
> "一局 3 站 + 路线图"第 4 步（共 4 步）。已完成：T024c `MMF.Run.RunController`（`Map`、`event Action StationStarted`、`event Action RunCompleted`）。**这次只做 d。**

## 目标
1. 顶部血条下面"已净化 3/5"那一行后面加上"　第 2/3 站"（X = 当前列 + 1，Y = 总列数），每站开始时更新。
2. 开始第 2、3 站时，地上所有掉落物（`MMF.Player.WorldItem`）清掉（餐车开走了，GDD §5.12）。飞在空中的扔出去的东西（`ThrownItem`）也清掉。第 1 站开始时不用清。

## 要做的事
1. `Assets/_MMF/Scripts/UI/PurifyProgressLabel.cs`：加一个 `RunController` 引用，订阅 `StationStarted`，文字变成 `已净化 {Current}/{Target}　第 {X}/{Y} 站`。没有 `RunController` 时（例如别的场景）只显示原来的文字。
2. 新脚本 `Assets/_MMF/Scripts/Run/StationCleanup.cs`（命名空间 `MMF.Run`）：订阅 `RunController.StationStarted`，第 2 站起清掉 `WorldItem.ActiveItems` 里所有掉落物（注意遍历时列表会变，先复制或倒着删；不要每帧分配）和场上的 `ThrownItem`（找一个不用每帧 `Find` 的办法，例如只在过站那一刻 `FindObjectsByType` 一次，这个不频繁，可以）。
3. 生成器：给 `PurifyProgressLabel` 填 `RunController`；把 `StationCleanup` 加到 `RunController` 同一个物体上并填引用。

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，序列化引用都不为空；全部 EditMode 测试通过（除了已知的 3 个队友叉子测试）
- [ ] Play：开局显示"已净化 0/5　第 1/3 站"；过站后"已净化 0/X　第 2/3 站"
- [ ] 过站时地上的掉落物和飞着的东西消失；背包、锅、手上的东西不受影响
- [ ] 第 1 站开局时地上已有的东西（如果有）不被清掉

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/UI/PurifyProgressLabel.cs` | 修改 | 加站数显示 |
| `Assets/_MMF/Scripts/Run/StationCleanup.cs` | 新增 | 过站清地上的东西 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只加第 3 条 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`ProjectSettings/`、`Packages/`、`Assets/_MMF/Data/Tuning/*.asset`、`Assets/_MMF/Data/Resources/`
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法

## 给用户的试玩步骤
1. 运行 `MMF/Build Prototype Scene`，按 Play：血条下面写着"第 1/3 站"。
2. 打赢一站选路：变成"第 2/3 站"，地上的东西没了，背包里的还在。
