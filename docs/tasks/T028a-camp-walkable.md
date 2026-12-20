# T028a — 营地改成能走动的小场地

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.13（"能走动的营地"）。
> "能走动的营地"第 1 步（共 3 步）：a 场地 + 人能走 + 镜头 → b 篝火按 E 升级 → c 餐车按 E 出发。**这次只做 a。**
> 已有：`CampSceneBuilder`（`MMF/Build Camp Scene`，现在生成一个全屏菜单）、`CampMenu`、`PlayerMovement`、`PlayerTuning`、`CameraTuning`（俯角）、`MMFControls.inputactions`（`Gameplay/Move`、`Gameplay/Dash`）。

## 目标
1. `MMF/Build Camp Scene` 生成一个**能走动的营地**：
   - 地面 **宽 × 高**（默认 16 × 12，放 `CampTuning`），颜色和战斗场景地面一样；四边有看不见的墙挡住（和战斗场景一样人走不出去）。
   - **篝火**占位：营地正中间，橙色方块（立着，和战斗场景物体一样的"立在地上"做法 + 影子），有碰撞，人不能穿过。
   - **餐车**占位：停在营地下边靠右的位置，深色长方块（大小大约 6 × 3.5，立着），有碰撞。
   - **人物**：出生在篝火左下旁边（离篝火约 2 格）。外观和战斗场景的玩家一样（橙色方块 + 影子）。
2. 人物能 **WASD 走、空格冲刺**（用 `PlayerMovement` + `PlayerTuning`，和战斗一样手感）。**不能打、没有背包**。
3. **镜头**：正交、俯角用 `CameraTuning.Pitch`（和战斗一样斜着看），**固定不动、铺满**整个营地（和 T025b 战斗车外固定镜头同样的"铺满"算法：取两方向里更近的那个，画面里只有营地；不用考虑背包栏）。窗口比例变了下一帧跟着更新。
4. 这一步原来的营地菜单（`CampMenu` 那个画布）**先保留但默认隐藏**（b 会把它改成篝火面板）。这一步营地里暂时不能升级、不能出发——可以接受，c 做完就能出发。

## 要做的事
1. `Assets/_MMF/Scripts/Data/CampTuning.cs`：加 `_campWidth` = 16、`_campHeight` = 12（float，`Min(1)`，标签"营地宽（重新生成营地场景生效）""营地高（重新生成营地场景生效）"）。
2. 新 `Assets/_MMF/Scripts/Camp/CampPlayerInput.cs`：只读 `Gameplay/Move`（→ `PlayerMovement.SetMoveDirection`）和 `Gameplay/Dash`（→ `PlayerMovement.TryDash`，方向用移动方向，没有移动时用 `LastMoveDirection`，和战斗里 `PlayerInputReader` 的冲刺一样）。用 `InputActionAsset` 引用 + `Clone`，`OnEnable` / `OnDisable` 开关、`OnDestroy` 释放（参考 `PlayerInputReader`）。**不要**在营地用 `PlayerInputReader`（它带背包、互动、攻击等）。
3. 新 `Assets/_MMF/Scripts/Core/FixedAreaCamera.cs`：给一个世界矩形（`Rect`，生成器填）+ `CameraTuning`，`LateUpdate` 里按俯角和 `aspect` 算"铺满"的正交大小、对准矩形中心（位置 / 旋转做法和 `FollowCamera.ApplyBounds` 一样：中心 + 旋转后往后退 `FollowCamera.CameraDistance`）。只在 aspect 或数值变了时重算也可以；不要每帧分配。
4. `Assets/_MMF/Editor/CampSceneBuilder.cs`：生成上面的世界（地面、四面墙、篝火、餐车、人物、镜头）。人物、立着的物体、影子的做法**复用** `PrototypeSceneBuilder` 里现有的辅助方法（例如 `CreateUprightVisual`、`CreateSprite`、阴影 / 方块 sprite 的加载）：把需要的那几个从 `private static` 改成 `internal static` 即可，**不要复制一份**，也不要改它们的内容。菜单画布保留，生成后 `SetActive(false)`。场景仍然存到 `Camp.unity`，Build Settings 不变。
5. `Assets/_MMF/Editor/PrototypeSceneBuilder.cs`：只允许把第 4 条要复用的辅助方法改成 `internal`，别的不动。

## 验收标准
- [ ] 编译无报错无警告；`MMF/Build Camp Scene` 连跑 3 次没问题、序列化引用都不为空；`MMF/Build Prototype Scene` 生成结果不变；全部 EditMode 测试通过（除了已知 3 个队友叉子测试）
- [ ] `MMF → 数值` →"营地"组多"营地宽 / 营地高"
- [ ] 打开 `Camp.unity` Play（Game 窗口 16:9）：画面里只有营地地面，看得到篝火、餐车、人物；WASD 能走、空格能冲刺；走不出营地、穿不过篝火和餐车；Console 无报错
- [ ] 战斗场景照常（R 重开、输了回营地都能进 Camp 场景，不报错）

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Data/CampTuning.cs` | 修改 | 加营地宽 / 高 |
| `Assets/_MMF/Scripts/Camp/CampPlayerInput.cs` | 新增 | 营地里的走 / 冲刺输入 |
| `Assets/_MMF/Scripts/Core/FixedAreaCamera.cs` | 新增 | 固定铺满镜头 |
| `Assets/_MMF/Editor/CampSceneBuilder.cs` | 修改 | 生成能走动的营地 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只把复用的辅助方法改成 `internal` |
| `Assets/_MMF/Scenes/Camp.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`ProjectSettings/`、`Packages/`、已有的 `Assets/_MMF/Data/Tuning/*.asset`、`Assets/_MMF/Data/Resources/`、`MMFControls.inputactions`、战斗场景
- 这次**不做**：篝火按 E 升级、"按 E"提示、左上角猫币（b）；餐车按 E 出发、去掉"出发"按钮（c）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 运行 `MMF/Build Camp Scene`，打开 `Camp.unity`，按 Play：能在营地里走动，看到篝火和餐车。
