# T028c — 走到餐车按 E 出发；去掉"出发"按钮

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.13（"能走动的营地"）。
> "能走动的营地"第 3 步（共 3 步，最后一步）。已完成：T028a 营地能走；T028b `CampStation`（能互动的地点 + 头上提示 + `Used` 事件）、篝火按 E 打开升级面板（`CampMenu`）、`CampPlayerInput` 的 E / Esc。**这次只做 c。**

## 目标
1. 营地里的**餐车**（生成器里的 "Truck"）也是一个 `CampStation`：人走到餐车碰撞框旁边（≤ 营地互动距离）时，餐车头上显示"**按 E 出发**"；按 E → 加载战斗场景 `Prototype`。
2. 升级面板里的"**出发**"按钮去掉（连同 `CampMenu` 里出发按钮的引用和逻辑）。
3. 面板开着时餐车提示也隐藏、按 E 只关面板（T028b 已经这样处理所有站点，确认餐车也生效）。

## 要做的事
1. 新 `Assets/_MMF/Scripts/Camp/CampDepart.cs`：很小的脚本，放在餐车上，订阅同物体的 `CampStation.Used` → `SceneManager.LoadScene("Prototype")`（场景名和原来出发按钮用的一样）。
2. `Assets/_MMF/Scripts/UI/CampMenu.cs`：删掉 `_depart` 字段、出发按钮的监听、`Configure` 里对应参数。别的不动。
3. `Assets/_MMF/Editor/CampSceneBuilder.cs`：
   - 餐车加 `CampStation`（引用同篝火）+ `CampDepart` + 头上提示"按 E 出发"（做法和篝火提示一样；把篝火提示那段抽成一个小的辅助方法两处共用，不要复制一份）。提示放在餐车显示物体顶上、看得清。
   - `CampPlayerInput._stations` 填两个：篝火、餐车。
   - 面板里不再生成"出发"按钮；"重置存档"位置不变。

## 验收标准
- [ ] 编译无报错无警告；`MMF/Build Camp Scene` 连跑 3 次、序列化引用都不为空；全部 EditMode 测试通过（除了已知 3 个队友叉子测试）
- [ ] Play：走近餐车头上出现"按 E 出发"，走开消失；按 E 进入战斗场景；面板里没有"出发"按钮
- [ ] 完整一圈：营地 → 餐车按 E 出发 → 输了按 R 回营地（人在篝火旁边）→ 篝火升级 → 再出发，Console 无报错

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Camp/CampDepart.cs` | 新增 | 餐车按 E 出发 |
| `Assets/_MMF/Scripts/UI/CampMenu.cs` | 修改 | 去掉出发按钮 |
| `Assets/_MMF/Editor/CampSceneBuilder.cs` | 修改 | 餐车站点 + 提示，去掉出发按钮 |
| `Assets/_MMF/Scenes/Camp.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`ProjectSettings/`、`Packages/`、`Assets/_MMF/Data/`、`MMFControls.inputactions`、战斗场景、`PrototypeSceneBuilder.cs`、`CampStation.cs`、`CampPlayerInput.cs`
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 运行 `MMF/Build Camp Scene`，打开 `Camp.unity` 按 Play：篝火按 E 升级，走到餐车按 E 出发。
