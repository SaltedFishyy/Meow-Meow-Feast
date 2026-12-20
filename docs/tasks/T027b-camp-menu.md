# T027b — 营地场景（菜单）：买升级、出发、重置存档

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.13。
> "营地"第 2 步（共 4 步）。已完成：T027a `MMF.Camp.CampSave` / `CampSaveStore`（`Load`、`Save`、`DefaultPath`）、`CampTuning`（"营地"组）、局里赚猫币。**这次只做 b**：营地场景和买升级。升级在局里生效留给 c，输了回营地留给 d。

## 目标
1. 新场景 `Assets/_MMF/Scenes/Camp.unity`，由新的生成器菜单 `MMF/Build Camp Scene` 生成（和 `PrototypeSceneBuilder` 一样：每次重新生成、能连着跑 3 次）。
2. 画面（全屏菜单，16:9，中文，用 `LegacyRuntime.ttf`，风格跟现有 HUD 一样简单）：
   - 标题"营地"，下面"猫币 x"（存档里的总数）。
   - 4 行升级，顺序：**玩家血量、移动速度、餐车血量、武器伤害**。每行：名字、"等级 x/3"、价格（"价格 y 猫币"，满级显示"已满级"）、"升级"按钮。猫币不够或满级时按钮变灰不能点。
   - 下面两个按钮："**出发**"（进战斗场景 `Prototype`）、"**重置存档**"（猫币和等级全部归 0，马上保存）。
3. 点"升级"：扣猫币、等级 +1、**马上保存**，画面刷新。
4. Build Settings 场景列表改成：`Camp.unity`（第 0 个，打开游戏先进营地）、`Prototype.unity`（第 1 个）。用户已同意改这个项目设置。

## 要做的事
1. `Assets/_MMF/Scripts/Camp/CampSave.cs`：`CampSave` 加 4 个等级字段（`int`）：`PlayerHealthLevel`、`MoveSpeedLevel`、`TruckHealthLevel`、`WeaponDamageLevel`（旧存档没有这些字段时读出来是 0，`JsonUtility` 本来就这样）。
2. `Assets/_MMF/Scripts/Data/CampTuning.cs`：加 `_upgradeCosts`（`int[]`，标签"升级价格（每一级，几个就是几级）"，默认 `{ 5, 10, 20 }`）和属性。**最高等级 = 数组长度**，不另外加字段。（每级加多少留给 c。）
3. 新 `Assets/_MMF/Scripts/Camp/CampUpgrades.cs`：`public enum UpgradeKind { PlayerHealth, MoveSpeed, TruckHealth, WeaponDamage }`；纯 C# 静态方法（不依赖 `MonoBehaviour`，方便测试）：`GetLevel(save, kind)`、`MaxLevel(tuning)`、`NextCost(save, kind, tuning)`（满级返回 -1）、`CanBuy(...)`、`TryBuy(save, kind, tuning)`（够钱且没满级 → 扣钱、升级、返回 true；不改存盘，存盘由调用的人做）。
   - 为了能在 EditMode 测试里不用 ScriptableObject 资产，`TryBuy` / `NextCost` 可以收 `IReadOnlyList<int> costs` 而不是 `CampTuning`。
4. 新 `Assets/_MMF/Scripts/UI/CampMenu.cs`：开始时读存档；画 / 刷新文字和按钮可不可点；按钮事件：升级（`TryBuy` 成功就 `Save`）、出发（`SceneManager.LoadScene("Prototype")`）、重置存档。只在变化时刷新，不每帧刷新。
5. 新 `Assets/_MMF/Editor/CampSceneBuilder.cs`：菜单 `MMF/Build Camp Scene`，生成相机（正交、深色背景和战斗场景外面一样 `(0.1, 0.12, 0.13)`）、Canvas（`ScaleWithScreenSize`，1280×720，和战斗场景一样）、上面的文字和按钮（uGUI `Button`）、**`EventSystem` + `InputSystemUIInputModule`**（营地是菜单，用标准 uGUI 点按钮；战斗场景不动）、`CampMenu` 并填好引用（`CampTuning` 用已有的 `Assets/_MMF/Data/Tuning/CampTuning.asset`，不存在就像 `PrototypeSceneBuilder` 一样创建）。保存场景；把 Build Settings 场景列表设成第 1 条那样（用 `EditorBuildSettings.scenes`）。
6. 新测试 `Assets/_MMF/Tests/EditMode/CampUpgradeTests.cs`：够钱能买、扣钱对、等级 +1；钱不够不能买；满级不能买、`NextCost` = -1；4 种升级互不影响。

## 验收标准
- [ ] 编译无报错无警告；`MMF/Build Camp Scene` 连跑 3 次没问题，序列化引用都不为空；`MMF/Build Prototype Scene` 照常；全部 EditMode 测试通过（除了已知 3 个队友叉子测试）
- [ ] Build Settings：Camp 第 0、Prototype 第 1
- [ ] `MMF → 数值` →"营地"组出现"升级价格"列表（5、10、20）
- [ ] 打开 Camp 场景 Play：显示存档猫币；钱够时点"升级" → 扣钱、等级变、存档里也变；钱不够 / 满级按钮灰；"重置存档"归 0；"出发"进入战斗场景并能正常玩（战斗场景的 R 重开仍然重开战斗场景）

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Camp/CampSave.cs` | 修改 | 加 4 个等级字段 |
| `Assets/_MMF/Scripts/Data/CampTuning.cs` | 修改 | 加升级价格 |
| `Assets/_MMF/Scripts/Camp/CampUpgrades.cs` | 新增 | 升级规则 |
| `Assets/_MMF/Scripts/UI/CampMenu.cs` | 新增 | 营地菜单 |
| `Assets/_MMF/Editor/CampSceneBuilder.cs` | 新增 | 生成营地场景 + Build Settings |
| `Assets/_MMF/Scenes/Camp.unity` | 由生成器创建 | — |
| `ProjectSettings/EditorBuildSettings.asset` | 由生成器更新 | 场景列表 |
| `Assets/_MMF/Tests/EditMode/CampUpgradeTests.cs` | 新增 | 升级规则测试 |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`Packages/`、除 `EditorBuildSettings.asset` 以外的 `ProjectSettings/`、已有的 `Assets/_MMF/Data/Tuning/*.asset`、`Assets/_MMF/Data/Resources/`、战斗场景和它的生成器
- 这次**不做**：升级在局里生效（c）、输了回营地 / 结算显示猫币（d）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 运行 `MMF/Build Camp Scene`，打开 `Camp.unity`，按 Play：看到营地菜单。
2. 先去战斗场景打一局赚猫币（或者在营地用"重置存档"测试），回到营地点"升级"。
3. 点"出发"进战斗场景。
