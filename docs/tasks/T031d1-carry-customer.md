# T031d1 — 新方向 ④a：按 E 扛起晕倒的顾客、放下

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"顾客"第 4 条。
> 原来的 T031d 拆成两半：**这次只做 d1（扛起和放下）**，椅子和绑人是 d2。

## 目标
1. 站在晕倒的顾客旁边按 **E** 扛起来，一次 1 个，顾客显示在玩家头顶。
2. 再按 E 放在脚下，他还是晕着，可以再扛。
3. 扛着时：走路速度 ×0.6；不能攻击、不能扔东西、不能丢东西（Q）、不能搬锅台、不能冲刺。
4. 玩家被打倒时，顾客掉在原地。
5. 扛着时进度条照常往下走；到 0 就变丧尸（出现在玩家脚边），玩家手里空了，速度恢复。

## 要做的事
1. 新数值文件类 `Scripts/Data/CarryTuning.cs`：`[TuningGroup("搬人", 15)]`
   - `_pickupRange` = 1，`Min(0)`，标签"多近能扛起顾客（格）"
   - `_carrySpeed` = 0.6，`Range(0.05, 1)`，标签"扛着时走路速度倍率"
   - 生成器用 `LoadOrCreateTuning<CarryTuning>("CarryTuning")`。先确认 15 这个顺序号没有别的组用，用了就往后取一个。
2. 新脚本 `Scripts/Player/PlayerCarry.cs`：
   - `Carrying`（是否扛着）、`TryInteract()`（E 键调用：扛着 → 放下；没扛 → 扛起范围内最近的晕倒顾客；都不是就返回 false）、`Drop()`。
   - 正在搬锅台时不能扛人。
   - 顾客被销毁（变丧尸、被移除）时自动清空状态、恢复速度。
   - 订阅 `PlayerHealth.Downed` → `Drop()`；组件关闭时也要放下。
   - 不要每帧 `Find`：晕倒的顾客用一个静态的活动列表（写法参考 `WorldItem.ActiveItems`），在 `CustomerStun` 里维护，销毁 / 关闭时移除。
3. `Customer`：加"被扛着"的状态和进入 / 离开的方法。扛着时跟着玩家走，只把身体、影子以外的显示抬到头顶，物体本身的位置在玩家脚下，这样变丧尸时出现在地面上。放下时位置必须在地图里、不能卡在车墙里；脚下就是玩家站的地方，本来就合法。不要用改 `timeScale` 或重新开启碰撞的办法。
4. `PlayerMovement`：加一个和现有 `SetSpeedMultiplier`、升级倍率**互相独立**的搬运倍率（`PlayerShove` 会随时把 `SetSpeedMultiplier` 改回 1，不能共用），以及扛着时不能冲刺。
5. `PlayerInteractor.CanDrop`：现在表示"没搬锅台"，武器、扔、丢都看它。扛着顾客时也要返回 false；`Lift()` 在扛着顾客时直接返回 false，不搬锅台、不出别的效果。名字可以保留。
6. `PlayerInputReader`：E 键先问 `PlayerCarry.TryInteract()`，返回 true 就不再收菜 / 放进锅；其他顺序不变。
7. 生成器 `PrototypePlayer`：玩家加 `PlayerCarry`，接好引用。**生成器会检查所有序列化引用，有空的就报错、不存场景**；同一物体上的组件用 `Awake` 里 `GetComponent`。
8. 测试 `Tests/EditMode/PlayerCarryTests.cs`：选范围内最近的晕倒顾客（写成能单独测的静态方法）；范围外选不到；搬运倍率不会被 `SetSpeedMultiplier(1)` 盖掉。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：打晕顾客 → 按 E 扛起、走得慢、打不了也扔不了 → 进车按 E 放下 → 恢复正常；再按 E 能再扛起
- [ ] 没晕的顾客按 E 扛不起来；旁边没有晕倒的顾客时，E 收菜、放进锅和以前一样
- [ ] 扛着时被打倒：顾客掉在原地，复活后速度正常
- [ ] 扛着时变丧尸：计数 +1，手里空了，速度恢复，没有报错

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/CarryTuning.cs`、`Scripts/Player/PlayerCarry.cs`、`Tests/EditMode/PlayerCarryTests.cs` | 新增 | |
| `Scripts/Combat/Customer.cs`、`Scripts/Combat/CustomerStun.cs` | 修改 | 只加第 2、3 条 |
| `Scripts/Player/PlayerMovement.cs`、`Scripts/Player/PlayerInteractor.cs`、`Scripts/Player/PlayerInputReader.cs` | 修改 | 只改第 4、5、6 条 |
| `Editor/SceneBuild/Prototype/PrototypePlayer.cs` | 修改 | 只改第 7 条 |

场景由 Claude 用生成器更新，不要手改。数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：椅子和绑人（d2）、按键提示文字（d2）、小食 / 主餐（e）、车上丧尸（f）、波次（g）、动物（h）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：打 3 下打晕粉色顾客，站到旁边按 E 扛起来，走进车里再按 E 放下。
