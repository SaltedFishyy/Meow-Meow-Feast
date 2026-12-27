# T031d2 — 新方向 ④b：车里 4 把椅子，把顾客绑上去

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"顾客"第 1、4、5 条。
> 上一步 T031d1 已完成（`PlayerCarry`：按 E 扛起 / 放下）。

## 目标
1. 车里有 4 把椅子。扛着顾客站在空椅子旁边按 **E**，顾客就绑到椅子上；附近没有空椅子就和现在一样放在脚下。
2. 绑好的顾客不能再搬下来，按 E 没反应（按 E 收菜、放进锅照旧）。
3. 绑好的顾客进度条照常走；变丧尸或被移除后，椅子空出来。
4. 绑好的顾客**不占**"场上最多几个"的名额，外面会继续来新顾客。
5. 按键提示：晕倒的顾客在扛得到的范围内时，他头上显示"按 E 扛起"；扛着并且旁边有空椅子时，那把椅子上显示"按 E 绑上"。

## 要做的事
1. 新脚本 `Scripts/Truck/TruckSeat.cs`：一把椅子。记录坐着谁（`Occupied`，坐的人被销毁就算空）、坐的位置。椅子有实心碰撞（和锅台一样，1 格大小），这样锅台不会放到椅子上。
2. 新脚本 `Scripts/Truck/TruckSeats.cs`：管所有椅子。
   - 按餐车内部大小摆位置（餐车长宽可调，参考 `FryingStation.Start` 用 `TruckArea` 算位置的做法）：右上角、右下角、左下角各一把，第 4 把在右墙正中；左上角留给锅台。**不能挡住上下两个门洞，不能互相重叠**；餐车调小到右墙放不下 3 把时，正中那把不出现。
   - `NearestFree(位置, 距离)`：范围内最近的空椅子，没有就返回空。选取规则写成能单独测试的静态方法。
3. `CarryTuning` 加：
   - `_seatRange` = 1，`Min(0)`，标签"多近能绑到椅子上（格，从椅子边算）"
   - `_seatCount` = 4，`Range(1, 4)`，标签"车里几把椅子（下次 Play 生效）"
4. `PlayerCarry.TryInteract()`：扛着时先找空椅子，有就绑上，没有就放下。
5. `Customer`：加"绑好了"的状态（`Seated`）和 `event` 通知。绑好后位置固定在椅子上、不能再被扛起（`PlayerCarry.Nearest` 要跳过他）。样子保持灰色压扁就行。
6. `CustomerSpawner`：顾客绑好的那一刻空出名额；之后他被移除时**不能再减一次**。
7. 新脚本 `Scripts/UI/CarryPrompt.cs`：第 5 条目标的提示文字。写法参考营地 `CampStation` 的"按 E"提示。文字只在需要时显示，不要每帧重新拼字符串。
8. 生成器：`PrototypeCooking` 或新的 `Editor/SceneBuild/Prototype/PrototypeSeats.cs`（优先新文件）生成 4 把椅子（棕色方块占位）和提示文字；在 `PrototypeSceneBuilder` 里调用并接好引用。**生成器会检查所有序列化引用，有空的就报错、不存场景**。
9. 测试 `Tests/EditMode/TruckSeatsTests.cs`：最近空椅子（跳过有人的、范围外的）；不同餐车大小（最小、10×6、12×7）下椅子都在车内、互不重叠、不挡门、不占左上角锅台格。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：扛着顾客到椅子旁按 E → 坐到椅子上，玩家恢复正常；再按 E 搬不下来；第 5 个顾客没有空椅子时放在脚下
- [ ] 有人绑好后外面还会来新顾客，场上（不算椅子上的）不超过"场上最多几个"
- [ ] 椅子上的顾客变丧尸后椅子能再用；计数只加 1
- [ ] 玩家能从上下两个门正常进出，锅台能搬、不能放在椅子上
- [ ] 两种提示文字该出现时出现、离开就消失

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Truck/TruckSeat.cs`、`Scripts/Truck/TruckSeats.cs`、`Scripts/UI/CarryPrompt.cs`、`Editor/SceneBuild/Prototype/PrototypeSeats.cs`、`Tests/EditMode/TruckSeatsTests.cs` | 新增 | |
| `Scripts/Data/CarryTuning.cs`、`Scripts/Player/PlayerCarry.cs` | 修改 | 只加第 3、4 条 |
| `Scripts/Combat/Customer.cs`、`Scripts/Combat/CustomerSpawner.cs` | 修改 | 只加第 5、6 条 |
| `Editor/PrototypeSceneBuilder.cs` | 修改 | 只加一处调用和引用 |
| `Editor/SceneBuild/Prototype/PrototypePlayer.cs` | 修改 | 只在需要接引用时改 |

场景由 Claude 用生成器更新，不要手改。数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：喂椅子上的顾客、小食 / 主餐（e）、车上丧尸的特殊行为（f）、波次（g）、动物（h）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：打晕顾客，按 E 扛进车里，走到棕色椅子旁按 E 绑上。
