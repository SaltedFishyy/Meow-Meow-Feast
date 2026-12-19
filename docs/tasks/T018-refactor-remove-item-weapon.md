# T018 — 整理：删掉旧的"物品武器挥砍"代码

> 给 Codex：先读 `AGENTS.md`。这是**整理任务**：只删代码，**游戏行为必须和现在完全一样**，不加新功能。

## 背景
- 以前左键攻击 = 背包选中格里的物品带 `WeaponDefinition`（旧平底锅）→ `PlayerAttack.TryAttack` 自己扇形判定打怪，`SwingFlash` 画一下扇形，`WeaponArc` 算扇形。
- 队友合并以后，旧平底锅物品和它的 `WeaponDefinition` 已经删掉，**项目里已经没有任何 `WeaponDefinition` 资源**。现在左键攻击只走武器工坊（`WorkshopWeaponController`，经 `PlayerAttack.PressWorkshopInput` / `TryAttack` 里的工坊分支）。
- 所以"物品武器挥砍"这一整套代码永远不会执行，要删掉。

## 要做的
1. **删除文件**（连同 `.meta`）：
   - `Assets/_MMF/Scripts/Data/WeaponDefinition.cs`
   - `Assets/_MMF/Scripts/Combat/WeaponArc.cs`
   - `Assets/_MMF/Scripts/Combat/SwingFlash.cs`
   - `Assets/_MMF/Tests/EditMode/WeaponArcTests.cs`
2. **`PlayerAttack.cs`**：只留"把左键转给武器工坊"的部分。
   - 删掉：物品武器分支（冷却 `_nextAttackTime`、`OverlapCircle` 判定、`_colliders`、`_hitMonsters`、`_filter`）、`Swung` 事件、用不到的 `using`。
   - 保留：`_truck` / `Truck`（`WorkshopWeaponController` 要用来判断"在车里不打怪"）、`HasWorkshopWeapon`、`PressWorkshopInput`、`ReleaseWorkshopInput`、`CancelWorkshop`、`Awake` 里找不到 `WorkshopWeaponController` 就加上的逻辑。
   - `TryAttack(Vector2)` 改成：有工坊武器 → `_workshop.Press(aim)`，没有 → `false`（队友的 PlayMode 测试在用这个方法）。
3. **`ItemDefinition.cs`**：删掉 `_weapon` 字段和 `Weapon` 属性。
4. **`PlayerInputReader.cs`**：左键那里 `else _attack.TryAttack(worldPosition);` 已经不会做任何事，删掉这个 `else` 分支（有工坊武器时照旧 `PressWorkshopInput`）。只改这一处。
5. **`PrototypeSceneBuilder.cs`**：
   - 删掉生成 "Swing Flash" 物体和 `SwingFlash` 组件的那段（`PlayerAttack` 和它的 `_truck` 引用保留）。
   - `LoadItem`（或同类方法）里 `data.FindProperty("_weapon")...` 这一行删掉。
6. **`Assets/_MMF/Tests/WorkshopRuntime/WorkshopMainSceneTests.cs`**（队友写的 PlayMode 测试）：只删用到 `Swung` 的两行（`int swings = 0; player.Swung += ...` 和 `Assert.That(swings, Is.Zero);`），`TryAttack(...) Is.False` 的断言保留。别的不动。
7. 重新生成场景（`MMF → Build Prototype Scene`）后，场景里不再有 "Swing Flash" 物体。物品数据 `Assets/_MMF/Data/Items/*.asset` 里残留的 `_weapon: {fileID: 0}` 行可以删掉（只删这一行），不删也行。

## 这次不做
- 不动武器工坊（`WorkshopWeaponController`、`WorkshopWeaponView`、`WorkshopAttackPreview`、技能包 `LocalPackages/...`）
- 不改 `Assets/_MMF/Data/Weapons/` 里的 `Skill_*.asset`（那是工坊技能，在用）
- 不修队友那个一直失败的 PlayMode 测试（夹子打不中的问题），只删 `Swung` 那两行
- 不改玩法、数值

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，引用都不为空；全部 EditMode 测试通过（少了 `WeaponArcTests` 那几个）
- [ ] 全项目 grep 不到 `WeaponDefinition`、`WeaponArc`、`SwingFlash`、`Swung`
- [ ] Play：左键用夹子打团子照旧能打中；在车里左键不打怪；选中别的格子左键不攻击；E / 左键搬锅台、扔东西、喂顾客照旧

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 / 删除 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Data/WeaponDefinition.cs`(+meta) | 删除 | — |
| `Assets/_MMF/Scripts/Combat/WeaponArc.cs`(+meta) | 删除 | — |
| `Assets/_MMF/Scripts/Combat/SwingFlash.cs`(+meta) | 删除 | — |
| `Assets/_MMF/Tests/EditMode/WeaponArcTests.cs`(+meta) | 删除 | — |
| `Assets/_MMF/Scripts/Combat/PlayerAttack.cs` | 修改 | 见第 2 条 |
| `Assets/_MMF/Scripts/Data/ItemDefinition.cs` | 修改 | 只删 `_weapon` / `Weapon` |
| `Assets/_MMF/Scripts/Player/PlayerInputReader.cs` | 修改 | 只删左键的 `else` 分支 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只删 Swing Flash 生成和 `_weapon` 那一行 |
| `Assets/_MMF/Tests/WorkshopRuntime/WorkshopMainSceneTests.cs` | 修改 | 只删 `Swung` 两行 |
| `Assets/_MMF/Data/Items/*.asset` | 可选修改 | 只删 `_weapon:` 行 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 删之前 grep 一遍脚本 GUID，确认没有别的场景 / 预制体引用
- 有不清楚的地方写进回报的"疑问"，不要自己决定
