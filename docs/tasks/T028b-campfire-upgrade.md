# T028b — 篝火按 E 打开升级面板；左上角猫币

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.13（"能走动的营地"）。
> "能走动的营地"第 2 步（共 3 步）。已完成 T028a：营地能走（`CampPlayerInput`、`FixedAreaCamera`、`CampSceneBuilder` 生成篝火 "Campfire"、餐车 "Truck"、人物），原来的菜单画布 `CampMenu` 现在被隐藏。**这次只做 b。** c（餐车按 E 出发、去掉"出发"按钮）下一步做。

## 目标
1. **能互动的地点**（通用，c 的餐车也要用）：人物离这个物体的碰撞框 ≤ **互动距离**（`CampTuning` 新数值，默认 **1** 格 🟡）时，物体头上显示一行提示文字（篝火："**按 E 升级**"）；离开就隐藏。面板打开时提示隐藏。
2. **按 E**（`Gameplay/PlaceInPan`，就是战斗里的 E）：
   - 面板没开、人在篝火范围内 → 打开**升级面板**；
   - 面板开着 → 关掉。**Esc** 也能关。
   - 面板开着时人**不能走、不能冲刺**（已经在走的要停下）。
3. **升级面板** = 原来的菜单内容（4 行升级 + "出发"按钮 + "重置存档"），放在屏幕中间一个半透明深色底板上，默认隐藏：
   - "出发"按钮这一步**先保留**（c 会去掉），保证这一步也能开局；
   - "重置存档"按钮变小，放在面板右下角；
   - 面板标题从"营地"改成"篝火"。
4. **猫币**：从面板里拿出来，**一直显示在屏幕左上角**（"猫币 x"），买东西 / 重置后马上更新。

## 要做的事
1. `Assets/_MMF/Scripts/Data/CampTuning.cs`：加 `_interactRange` = 1f（`Min(0)`，标签"营地互动距离（格）"）。
2. 新 `Assets/_MMF/Scripts/Camp/CampStation.cs`：放在篝火（c 里也放在餐车）上。序列化：`CampTuning`、自己的 `Collider2D`、人物 `Transform`、提示物体 `GameObject`。公开 `bool InRange`（用 `Collider2D.ClosestPoint` 到人物位置的距离 ≤ 互动距离）、`event Action Used`、`void Use()`、`void SetPromptHidden(bool)`（面板打开时隐藏提示）。`Update` 里只算距离、开关提示（不分配、不 `Find`）。
3. `Assets/_MMF/Scripts/UI/CampMenu.cs`：加面板根物体引用 `_panel`、`bool IsOpen`、`Open()` / `Close()`、`event Action<bool> OpenChanged`（或同等做法）；订阅篝火 `CampStation.Used` → `Open()`。猫币文字不在面板里，一直显示。别的逻辑（买、重置、出发、数值窗口刷新）不变。
4. `Assets/_MMF/Scripts/Camp/CampPlayerInput.cs`：加 E（`Gameplay/PlaceInPan`）和 Esc（代码里 `new InputAction(binding: "<Keyboard>/escape")`，不要改 `MMFControls.inputactions`）。E：面板开着 → 关；否则第一个 `InRange` 的 `CampStation` → `Use()`。Esc：面板开着 → 关。面板开着时忽略移动 / 冲刺，并停下（`SetMoveDirection(zero)`、`CancelDash()`）；关掉后按当前按着的方向继续走。站点列表和 `CampMenu` 用序列化引用。
5. `Assets/_MMF/Editor/CampSceneBuilder.cs`：
   - 篝火上加 `CampStation` + 提示文字（世界里的 `TextMesh`，做法参考 `PrototypeSceneBuilder` 里 "Revive Countdown"：挂在立着的显示物体的父物体下、在篝火头上、白色、居中、看得清），文字"按 E 升级"，默认隐藏；
   - 画布：猫币移到左上角；其余内容放进 "Panel"（半透明深色底板，居中），标题"篝火"，重置按钮缩小放右下角；画布本身**不再隐藏**，"Panel" 默认隐藏；
   - 填好所有引用。

## 验收标准
- [ ] 编译无报错无警告；`MMF/Build Camp Scene` 连跑 3 次、序列化引用都不为空；全部 EditMode 测试通过（除了已知 3 个队友叉子测试）
- [ ] `MMF → 数值` →"营地"组多"营地互动距离（格）"
- [ ] Play：左上角一直显示"猫币 x"；走近篝火头上出现"按 E 升级"，走开消失；按 E 打开面板，人不能动；能买升级、猫币马上变；按 E 或 Esc 关掉，又能走；离篝火远时按 E 没反应
- [ ] 面板里"出发"仍能开局；"重置存档"在右下角、能用；Console 无报错

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Data/CampTuning.cs` | 修改 | 加互动距离 |
| `Assets/_MMF/Scripts/Camp/CampStation.cs` | 新增 | 能互动的地点 + 提示 |
| `Assets/_MMF/Scripts/Camp/CampPlayerInput.cs` | 修改 | E / Esc、面板开着不能动 |
| `Assets/_MMF/Scripts/UI/CampMenu.cs` | 修改 | 面板开 / 关，猫币常显 |
| `Assets/_MMF/Editor/CampSceneBuilder.cs` | 修改 | 篝火站点 + 提示、画布布局 |
| `Assets/_MMF/Scenes/Camp.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`ProjectSettings/`、`Packages/`、已有的 `Assets/_MMF/Data/Tuning/*.asset`、`Assets/_MMF/Data/Resources/`、`MMFControls.inputactions`、战斗场景、`PrototypeSceneBuilder.cs`
- 这次**不做**：餐车按 E 出发、去掉"出发"按钮（c）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 运行 `MMF/Build Camp Scene`，打开 `Camp.unity` 按 Play：走到篝火旁按 E 升级，按 E / Esc 关掉。
