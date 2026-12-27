# T033c — 餐桌 ③：座位上变的丧尸先挣脱绳子

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"异化 / 治愈条"第 4～6 条。
> T033a、b1、b2 已完成。这是餐桌的最后一步。

## 目标
1. **绑在座位上**的顾客变成丧尸后，先原地挣扎 **2 秒**，挣脱后才开始追人、攻击。
2. 挣扎时有明显提示：身体快速左右晃，头顶橙色大字"**挣脱绳子！**"。挣脱后晃动和字都消失。
3. 挣扎时**可以被打**：扣血、闪白、能打死，但不会被打退，也不会自己移动或攻击。打死了照常消失，字也一起消失。
4. 没绑着的（在地上、被扛着、在车外）变丧尸 → 没有这 2 秒，和现在一样。波次来的丧尸也没有。
5. "变丧尸 +1"照旧在变的那一刻算，座位照旧马上空出来，同桌的人不受影响。

## 要做的事
1. `DiningTuning`（"餐桌"组）加 `_breakFreeSeconds` = 2，`Min(0)`，"座位上变的丧尸几秒挣脱绳子"。挣扎中在 Play 里改马上生效；填 0 = 直接攻击。
2. 新脚本 `Scripts/Combat/BoundZombie.cs`：管计时和"现在是不是还绑着"。挂在丧尸模板（"Turned Zombie Template"）上，默认不绑；`TurnedZombies` 生成时决定要不要绑。
3. `Monster`：绑着时 `FixedUpdate` 不选目标、不移动、不攻击，击退也清掉（不能攒到挣脱后突然飞出去）。没有 `BoundZombie` 的怪物走法一点都不能变。
4. `CustomerSpawner.OnTurned` → `TurnedZombies.SpawnAt`：把"是不是坐着"传过去。
5. 新脚本 `Scripts/UI/BoundZombieView.cs`：晃动和文字。晃动只动画面，不动碰撞体；结束后画面回到原位。文字做法参考 `CarryPrompt` / 生成器里的 "Carry Prompt"，朝向镜头，不被车墙和顾客挡住。晃动幅度、速度是画面常量，不进数值窗口。
6. 生成器：在建丧尸模板的地方加组件和文字。**生成器会检查所有序列化引用，有空的就报错、不存场景**。波次和顾客变的用同一个模板，波次的不能显示文字。
7. 测试 `Tests/EditMode/BoundZombieTests.cs`：没绑过 = 不绑；绑了 2 秒内 = 绑着，到时间 = 松开；中途改秒数按新的算；0 秒 = 马上松开。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：坐着的顾客变丧尸 → 2 秒内位置不变、玩家站在旁边也不掉血、晃动并显示文字 → 之后正常攻击、能追出车
- [ ] 挣扎时用叉子打：扣血，不后退；能打死
- [ ] 车外、地上、被扛着时变的：立刻行动，没有文字
- [ ] 波次丧尸和以前一样，没有文字

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Combat/BoundZombie.cs`、`Scripts/UI/BoundZombieView.cs`、`Tests/EditMode/BoundZombieTests.cs` | 新增 | |
| `Scripts/Data/DiningTuning.cs` | 修改 | 只加第 1 条 |
| `Scripts/Combat/Monster.cs` | 修改 | 只加第 3 条 |
| `Scripts/Combat/TurnedZombies.cs`、`Scripts/Combat/CustomerSpawner.cs` | 修改 | 只改第 4 条 |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 修改 | 只加第 6 条 |
| `Editor/PrototypeSceneBuilder.cs` | 修改 | 只在需要多传镜头参数时改那一行 |

场景由 Claude 用生成器更新，不要手改。已有的数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：改其他数值；绳子的美术；声音
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：绑好顾客不喂，等他变丧尸，看到他晃 2 秒、头顶"挣脱绳子！"，之后才来打你。
