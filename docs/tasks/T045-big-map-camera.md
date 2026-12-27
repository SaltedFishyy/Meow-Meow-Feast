# T045 — 大地图和跟随镜头

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"大地图和开车"。

## 目标
`Prototype` 场景的地图变成 120 × 50，车停在正中间；车外镜头跟着玩家走。这个小任务**只做地图大小和镜头**，不做开车、树、环境、顾客分布（后面 T046～T050）。

## 要做的事
1. **数值**：新 `Scripts/Data/WorldTuning.cs`，`[TuningGroup("大地图", 23)]`：
   - "地图宽" = 120、"地图高" = 50（`Min(1)`）
   - "车外镜头大小（越大看得越远）" = 11（`Min(0.01)`）
2. **地图**：`MapBounds` 加一个可选引用 `WorldTuning _world`。有就用它的宽高，没有就和现在一样用 `MapTuning`。
3. **镜头**：`FollowCamera` 加同样的可选引用。有的话：车外**永远跟着玩家**（不看 `FixedOutside`），车外大小用 `WorldTuning` 的；进车、出车的平滑过渡、延迟、不露出地图外、车里镜头都照现在的规则。没有引用时和现在**完全一样**。
4. **生成器**：`Prototype` 的 `MapBounds` 和 `FollowCamera` 接上 `WorldTuning`（`LoadOrCreateTuning`）。蘑菇、动物、丧尸波次本来就读地图大小或固定点，这次不改。

`Combat Prototype` 和 `Camp` 场景共用 `MapTuning`、`CameraTuning`：这两个文件的数值和字段名都不许动，那两个场景不能有任何变化。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：有 / 没有 `WorldTuning` 时 `WorldRect` 分别是哪个大小
- [ ] Play：走到地图四边和四角，画面里一直有玩家，也不露出地图外（下边可以照现在的规则多露背包栏那么高）；进出车平滑，没有跳一下；改"大地图"里的三个数，Play 中立刻生效

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/WorldTuning.cs`、`Tests/EditMode/WorldMapTests.cs` | 新增 | |
| `Scripts/Core/MapBounds.cs`、`Scripts/Core/FollowCamera.cs` | 修改 | 可选引用 |
| `Editor/PrototypeSceneBuilder.cs` | 修改 | 接引用 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
