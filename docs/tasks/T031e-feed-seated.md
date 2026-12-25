# T031e — 新方向 ⑤：喂绑好的顾客（小食拖时间，主餐推进治愈）

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"异化 / 治愈条"和"喂饭"。
> 上一步 T031d2 已完成（椅子、`Customer.Seated`）。

## 目标
1. **只能喂绑在椅子上的顾客**。没绑的（游荡、还手）不吃，食物照旧弹开；晕在地上的照旧穿过去。
2. **小食（煎蘑菇）**：20 秒内进度不往下掉。连着吃小食，每次的秒数是上一次的一半（20 → 10 → 5……）；还没停完又吃，秒数**加在剩余时间后面**。
3. **主餐（煎怪肉、煎怪臂、煎怪腿）**：进度 +25，最多到 100；吃过主餐后，下一次小食恢复成 20 秒。主餐不取消还没停完的时间。
4. 进度到 **100** 就治愈：不再掉，身上变亮，1 秒后消失，椅子空出来，"已救 +1"。没到 100 时可以继续喂。
5. 生的食材、焦土喂不进去，会弹开。
6. 停住不掉的时候，头顶进度条变成浅蓝白色，停完变回原来的颜色。

## 要做的事
1. `ItemDefinition`：把 `_feedsCustomer`（是 / 否）换成枚举：不能喂 / 小食 / 主餐。`FeedsCustomer` 删掉，不留两套。`PrototypeItems.LoadItem` 的参数跟着换；煎蘑菇 = 小食，煎怪肉和 `PrototypeMonsters` 里那些"煎…" = 主餐。物品 `.asset` 由生成器更新，不要手改。
2. `CustomerTuning`（"顾客"组）加：
   - `_snackSeconds` = 20，`Min(0)`，标签"小食让进度停几秒"
   - `_snackRepeat` = 0.5，`Range(0, 1)`，标签"连着吃小食，每次效果剩多少（0.5 = 减半）"
   - `_mainProgress` = 25，`Range(0, 100)`，标签"主餐加多少进度"
   - `_purifySeconds` 的标签改成"治愈后几秒消失"（字段名不变）
3. `CustomerCondition`：加吃小食、吃主餐的方法，以及"是否停住""治愈"事件。治愈和变丧尸只会发生其中一个，而且只发生一次。一帧时间比剩余停住时间长时，多出来的部分要正常往下掉。纯逻辑，不依赖 Unity 对象。
4. `Customer.TryFeed`：改成接收食物种类，只在 `Seated` 并且还没治愈时返回 true。原来"喂一次就净化"的流程改成**治愈时**才走。
5. `ThrownItem`：按食物种类喂。**注意**：晕倒时 `CustomerStun` 关掉了顾客的碰撞框和刚体模拟，关掉的碰撞框 `bounds` 是空的，食物会直接穿过去。绑上椅子时（`Customer.Sit`）要让他重新能被扔到：刚体设成 `Static` 并恢复模拟，碰撞框打开并设成 `isTrigger`。武器仍然打不到他（`MonsterSkillTarget` 继续关着），也不能推动或挡住玩家（椅子本身有碰撞）。
6. `CustomerConditionBar`：第 6 条目标的颜色，颜色做成序列化字段。
7. 测试：`CustomerConditionTests` 补：小食停住 20 秒、连吃减半、叠加、吃过主餐恢复、主餐 +25、到 100 只治愈一次、停住期间多余时间照常掉、治愈后不会变丧尸。原来"喂一次就停"的测试按新规则改。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：绑好的顾客，扔煎蘑菇 → 条变浅蓝白、停 20 秒；扔煎怪肉 → +25；喂到 100 → 变亮消失、已救 +1、椅子空了
- [ ] 扔生肉、焦土到绑好的顾客身上：弹开，不被吃掉
- [ ] 扔煎怪肉到没绑的顾客身上：弹开，不被吃掉
- [ ] 救够 5 个显示"完成"，和以前一样
- [ ] `FeedsCustomer` / `_feedsCustomer` 在代码里没有残留

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/ItemDefinition.cs`、`Scripts/Data/CustomerTuning.cs` | 修改 | 只改第 1、2 条 |
| `Scripts/Combat/CustomerCondition.cs`、`Scripts/Combat/Customer.cs` | 修改 | 只改第 3、4、5 条 |
| `Scripts/Player/ThrownItem.cs` | 修改 | 只改喂食判断那一处 |
| `Scripts/UI/CustomerConditionBar.cs` | 修改 | 只改第 6 条 |
| `Editor/SceneBuild/Prototype/PrototypeItems.cs`、`PrototypeCooking.cs`、`PrototypeMonsters.cs` | 修改 | 只改食物种类参数 |
| `Tests/EditMode/CustomerConditionTests.cs` | 修改 | 第 7 条 |

场景和物品资产由 Claude 用生成器更新，不要手改。数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：车上丧尸的特殊行为、车里用武器（f）、波次（g）、蘑菇再长和动物（h）、顾客偏好
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：打晕顾客，按 E 扛进车里绑到椅子上；出去打团子拿肉、摘蘑菇，回车里煎好，右键扔到他身上，喂到条满。
