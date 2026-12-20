# T027c — 营地升级在局里生效

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.13。
> "营地"第 3 步（共 4 步）。已完成：T027a 存档 / 猫币，T027b 营地菜单（`CampSave` 有 `PlayerHealthLevel`、`MoveSpeedLevel`、`TruckHealthLevel`、`WeaponDamageLevel`；`CampUpgrades`、`UpgradeKind`；`CampTuning`）。**这次只做 c**：战斗场景开局读存档，让 4 种升级生效。

## 目标（每局开局读一次存档，按等级加成）🟡
| 升级 | 每级 | 作用在 |
|---|---|---|
| 玩家血量 | **+1** 格最大血 | `PlayerHealth` 的最大血（满血开局、倒地复活也按新的最大血） |
| 移动速度 | **+10%** | `PlayerMovement` 的走路最高速度（乘 `1 + 0.1 × 等级`）；冲刺不变 |
| 餐车血量 | **+20** 最大血 | `TruckHealth` 的最大血（满血开局） |
| 武器伤害 | **+10%** | 玩家武器（`WorkshopWeaponController` 当伤害来源时）打到 `MonsterSkillTarget` 的伤害（乘 `1 + 0.1 × 等级`，包括流血） |

## 要做的事
1. `Assets/_MMF/Scripts/Data/CampTuning.cs`：加 4 个值（`TuningLabel`，`Min(0)`）：
   - `_playerHealthPerLevel`（int）= 1，"玩家血量每级 +几格"
   - `_moveSpeedPerLevel`（float）= 0.1，"移动速度每级 +几成（0.1 = 10%）"
   - `_truckHealthPerLevel`（int）= 20，"餐车血量每级 +几滴"
   - `_weaponDamagePerLevel`（float）= 0.1，"武器伤害每级 +几成（0.1 = 10%）"
2. 新 `Assets/_MMF/Scripts/Camp/CampBonuses.cs`：纯 C#（`readonly struct` 或静态方法），由 `CampSave` + 这 4 个每级数值算出 `ExtraPlayerHealth`、`MoveSpeedMultiplier`、`ExtraTruckHealth`、`WeaponDamageMultiplier`。参数用普通数字，方便 EditMode 测试，不依赖 ScriptableObject 资产。
3. 新 `Assets/_MMF/Scripts/Camp/CampUpgradeApplier.cs`（`MonoBehaviour`，`[DefaultExecutionOrder(-200)]`，放在 "Run" 物体上）：`Awake` 里读一次存档（`CampSaveStore.Load(CampSaveStore.DefaultPath)`），算加成，调用下面各组件的设置方法。必须在 `PlayerHealth.OnEnable`、`TruckHealth.Awake` 读最大血**之前**设置好（检查执行顺序；如果 `DefaultExecutionOrder` 管不住某个组件，就让那个组件在设置方法里自己刷新一次 `Max` / `Current`）。
4. 在现有组件上各加一个**小**入口（只加这些，不改其他逻辑）：
   - `PlayerHealth`：`SetBonusMaxHealth(int)`；`Max = _tuning.MaxHealth + bonus`（开局和复活两处都用）。
   - `TruckHealth`：`SetBonusMaxHealth(int)`；`Max = _tuning.MaxHealth + bonus`。
   - `PlayerMovement`：`SetUpgradeSpeedMultiplier(float)`，和现有的 `SetSpeedMultiplier`（蓄力 / 推人时用）**分开、相乘**，不能互相覆盖；`MaxSpeed`（"Unmodified"）保持不变。
   - `WorkshopWeaponController`：`public float DamageMultiplier { get; set; } = 1f;`
   - `MonsterSkillTarget.ReceiveDamage`：`source` 是 `WorkshopWeaponController` 时伤害乘它的 `DamageMultiplier`（直接伤害和流血都走这里）。
5. 生成器 `PrototypeSceneBuilder.cs`：把 `CampUpgradeApplier` 加到 "Run" 物体上，填 `CampTuning`、`PlayerHealth`、`TruckHealth`、`PlayerMovement`、`WorkshopWeaponController` 引用。
6. 新测试 `Assets/_MMF/Tests/EditMode/CampBonusesTests.cs`：0 级全部不变（+0、×1）；各等级算得对；4 种互不影响。

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，序列化引用都不为空；全部 EditMode 测试通过（除了已知 3 个队友叉子测试）
- [ ] `MMF → 数值` →"营地"组多 4 个值
- [ ] 存档全 0：Play 和现在完全一样（玩家 5 格血、车 100 血、速度、伤害都不变）
- [ ] 存档玩家血量 2 级、餐车血量 1 级、速度 1 级、伤害 3 级：开局玩家 7 格血、车 120 血；走路最高速度 ×1.1；蓄力 / 推人减速仍然生效并且和升级相乘；打团子伤害 ×1.3
- [ ] 倒地复活后还是加成后的满血

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Data/CampTuning.cs` | 修改 | 加 4 个每级数值 |
| `Assets/_MMF/Scripts/Camp/CampBonuses.cs` | 新增 | 算加成 |
| `Assets/_MMF/Scripts/Camp/CampUpgradeApplier.cs` | 新增 | 开局应用 |
| `Assets/_MMF/Scripts/Player/PlayerHealth.cs` | 修改 | 加 `SetBonusMaxHealth`，Max 加 bonus |
| `Assets/_MMF/Scripts/Truck/TruckHealth.cs` | 修改 | 加 `SetBonusMaxHealth`，Max 加 bonus |
| `Assets/_MMF/Scripts/Player/PlayerMovement.cs` | 修改 | 加升级速度倍数 |
| `Assets/_MMF/Scripts/Combat/WorkshopWeaponController.cs` | 修改 | 只加 `DamageMultiplier` 属性 |
| `Assets/_MMF/Scripts/Combat/MonsterSkillTarget.cs` | 修改 | `ReceiveDamage` 乘倍数 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只加第 5 条 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |
| `Assets/_MMF/Tests/EditMode/CampBonusesTests.cs` | 新增 | 加成测试 |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`（队友的武器包）、`ProjectSettings/`、`Packages/`、已有的 `Assets/_MMF/Data/Tuning/*.asset`、`Assets/_MMF/Data/Resources/`、营地场景
- 这次**不做**：输了回营地、结算显示猫币（d）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法

## 给用户的试玩步骤
1. 在营地买几级升级，点"出发"。
2. 看左上角血格变多、顶部车血变多、走得更快、打团子掉血更多。
