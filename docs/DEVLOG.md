# 开发日志

最新的写在最上面。每条：日期 · 任务 · 做了什么 · 改动文件 · 怎么试玩 · 遗留问题。

---

## 2026-12-24 · T031d2 新方向 ④b：车里 4 把椅子，把顾客绑上去

**做了什么**
- 新 `TruckSeat`（坐着谁）、`TruckSeats`（按餐车大小摆位置、找最近的空椅子）、`CarryPrompt`（"按 E 扛起 / 绑上"提示）、生成器 `PrototypeSeats`。
- `PlayerCarry`：扛着时先找空椅子，没有就放脚下；绑好的不能再扛起。
- `CustomerSpawner`：绑上那一刻空出名额，之后移除不再减第二次。
- 新数值（搬人组）："多近能绑到椅子上"1、"车里几把椅子"4。

**审查 / 实测**
- 编译 0 错误 0 警告；生成器跑 3 次都存下，引用 270 个，空 0；EditMode 233 过，3 个失败仍是队友叉子测试。
- Play：4 个都能绑上，按 E 搬不下来；第 5 个放在脚下；绑好的不占名额，外面照样补，最多 3 个；椅子上的顾客变丧尸后椅子空出来，计数只加 1；提示字该出现时出现；上下门能走，锅台压不到椅子上。Console 无报错。
- 最小餐车（4×3）放不下椅子，会挡门的就不出现，已写进 GDD。

---

## 2026-12-24 · T031d1 新方向 ④a：按 E 扛起晕倒的顾客、放下

**做了什么**
- 新 `PlayerCarry`（扛起最近的晕倒顾客、放下；被打倒或顾客消失时自动清空）、`CarryTuning`（"搬人"组：多近能扛起 1 格、扛着时速度 ×0.6）。
- 扛着时：不能攻击、扔、丢、搬锅台、冲刺；搬运倍率和推怪、升级倍率互相独立。
- 物体位置跟在玩家脚下，只把身体和进度条抬到头顶；`CustomerStun.Active` 是晕倒顾客的列表。

**审查 / 实测**
- 编译 0 错误 0 警告；生成器跑 3 次都存下，引用 264 个，空 0；EditMode 228 过，3 个失败仍是队友叉子测试。
- Play：没晕的、太远的扛不起来；扛起后速度 10 → 6，冲刺 / 攻击 / 扔 / 搬锅台都不行；车里放下后恢复，能再扛；被打倒时掉在原地、复活后速度正常；扛着变丧尸时计数 +1、手里空了。另外不暂停真按了 E、D、Q，都对。Console 无报错。

---

## 2026-12-24 · T031c2 新方向 ③b：顾客被打才还手，打 3 下就晕

**做了什么**
- 新 `CustomerStun`（计数、还手中、晕了）、`CustomerStunView`（变灰压扁）。武器打顾客只算次数，不扣血；流血不算；0.2 秒内连着打中只算一下。
- 还手时追玩家、扑玩家；玩家进车、倒地或走远就回去游荡；永远不打餐车。晕了不能喂，进度条照走。
- 新数值（顾客组）："打几下会晕"3、"几秒内连着打中只算一下"0.2。
- `CustomerSpawner` 不再管顾客死亡（打不死了）；`MonsterAttack._truckRoutine` 改成自己取。

**审查 / 实测**
- 编译 0 错误 0 警告；生成器跑 3 次都存下，引用 263 个，空 0；EditMode 225 过，3 个失败仍是队友叉子测试。
- Play 用真武器（叉子）打：第 1 下后追人、扑到玩家扣 1 血；躲进车里他走开，餐车 100 血不变；第 3 下倒地变灰、不动，再打没反应；顾客血量没变；进度到 0 变丧尸。对照的团子照常掉血。Console 无报错。
- **没实测**：用夹子夹着时打晕（只看了代码）。

---

## 2026-12-24 · T031c1 新方向 ③a：顾客在地图上游荡

**做了什么**
- 新 `CustomerWander`：在地图里、餐车外随机选点，走到停 1 秒，被挡住 2 秒就换点。`MonsterTargeting` 有这个组件就听它的。
- 顾客去掉攻击和打车；`CustomerSpawner` 开局先生成 2 个，出现位置随机，删掉固定出生点和第一次延迟。
- 新数值（顾客组）："开局有几个"2、"出现和走动时离餐车最近几格"3、"走到后停几秒"1；"每隔几秒来一个"默认改成 25（已有数值文件不动）。
- 头顶进度条加深色底框。
- **Claude 直接改的一处**：Codex 去掉顾客的 `MonsterTruckRoutine` 后，`MonsterTargeting._truckRoutine` 成了空引用，生成器检查报错、场景没存下来。改成 `Awake` 里自己取，不再序列化。

**审查 / 实测**
- 编译 0 错误 0 警告；生成器跑 3 次都存下，引用 262 个，空 0；EditMode 222 过，3 个失败仍是队友叉子测试。
- Play（模拟 14 秒）：开局 2 个、最多 3 个；没有走进餐车或走出地图；关掉团子后玩家贴着顾客，血量不变，餐车不掉血。Console 无报错。

---

## 2026-12-24 · T031b 新方向 ②：异化 / 治愈条，走到头变丧尸

**做了什么**
- 新 `CustomerCondition`（一个顾客的进度，纯 C#）、`CustomerConditionBar`（头顶进度条，紫 → 绿，取代"饿"字）、`TurnedZombies`（原地生成一只丧尸，死后不重生）。
- `RescueGoal` 加变丧尸计数和 `Failed`；`MissionLabel` 显示"已救 x/5　变丧尸 y/3"；`GameOverScreen` 接上失败。
- 新数值：顾客组"出现时的进度"50、"每秒往丧尸走多少"0.4；任务组"变丧尸几个算失败"3。

**审查 / 实测**
- 编译 0 错误 0 警告；生成器跑 3 次引用 274 个，空 0；EditMode 218 过，3 个失败仍是队友叉子测试。
- Play：进度从 50 开始、每秒 -0.4，条长跟着变；到 0 原地变丧尸、计数 +1；丧尸打死后消失不重生；第 3 个 → "失败"，按 R 重开。Console 无报错。

---

## 2026-12-24 · T031a 新方向 ①：拿掉选路和猫币，断开营地

**做了什么**
- 新 `MissionTuning`（"任务"组，救好 5 个算完成）、`RescueGoal`（计数）、`MissionLabel`（"已救 x/5"）；`GameOverScreen` 完成 / 失败都是"按 R 重新开始"，重新加载当前场景。
- 删掉：`RouteMap`、`RouteMapView`、`RunController`、`StationCleanup`、`RunTuning`（含数值文件）、`RunCoins`、`CoinLabel`、`PurifyGoal`、`PurifyProgressLabel` 和对应测试；`CustomerSpawner.ClearAll`、`MonsterSpawner.ResetAll` / `RespawnMultiplier`、`CampTuning` 的 3 个猫币奖励。
- 营地场景和代码保留，战斗场景不再挂 `CampUpgradeApplier`；打开游戏先进 `Prototype`。

**审查 / 实测**
- 编译 0 错误；生成器各跑 3 次，战斗场景引用 250 个、营地 20 个，空 0；EditMode 211 过，3 个失败仍是队友叉子测试。
- Play：救够 5 个 → "完成"；餐车血 0 → "失败"；两种按 R 都重开，timeScale 回到 1。Console 无报错。

**遗留**
- 队友的 `Combat Prototype` 场景里还挂着已删的 `PurifyGoal`、`PurifyProgressLabel`，会有"缺脚本"警告。没动她的场景。

---

## 2026-12-19 · T030b 整理：战斗场景生成器按区域拆文件

**做了什么**（整理任务，用户同意；行为不变）
- `PrototypeSceneBuilder` 的方法原样搬进 `Editor/SceneBuild/Prototype/`：`PrototypeMonsters`（怪物、顾客、掉落）、`PrototypePlayer`（玩家、镜头）、`PrototypeCooking`（煎锅台、锅的画面）、`PrototypeHud`（背包栏、血条、路线图、结算）、`PrototypeItems`（食材数据）。
- `PrototypeSceneBuilder.cs` 只留菜单 `Build()`（按顺序拼起来）、餐车、注册场景、检查引用：**1116 → 232 行**。

**审查 / 实测**
- 编译 0 错误 0 警告；新旧代码行逐行对比一致（只搬家、改访问修饰符和类名前缀）；两个场景快照和整理前**逐行一致**；EditMode 222 过，3 个失败仍是队友叉子测试。

---

## 2026-12-19 · T030a 整理：场景生成器共用方法抽出来

**做了什么**（整理任务，用户同意；行为不变）
- 新 `Editor/SceneBuild/BuildAssets.cs`：`LoadOrCreateTuning<T>`（取代 12 处几乎一样的读数值文件代码；文件在但读不到就报错，不覆盖调过的值）、`SetReference`、`LoadPlaceholder`、`EnsureFolder`、共用路径常量。
- 新 `Editor/SceneBuild/BuildObjects.cs`：`CreateSprite`、`CreateWall`、`CreateUprightVisual`。
- `PrototypeSceneBuilder` 删掉这些方法（1116 → 约 880 行）；`CampSceneBuilder` 不再借 `PrototypeSceneBuilder` 的方法。

**审查 / 实测**
- 编译 0 错误 0 警告；整理前后两个场景的快照（每个物体、组件、序列化值，约 1.8 万行）**逐行一致**；EditMode 222 过，3 个失败仍是队友叉子测试。

---

## 2026-12-19 · T028c 餐车按 E 出发

**做了什么**
- 新 `Scripts/Camp/CampDepart.cs`：餐车 `CampStation.Used` → 加载 `Prototype`。
- `CampMenu` 去掉"出发"按钮和相关代码；`CampSceneBuilder` 把站点 + 提示抽成 `CreateStation` 两处共用，餐车头上"按 E 出发"，`CampPlayerInput` 站点列表 = 篝火、餐车。
- **能走动的营地 T028a～c 全部完成**。

**审查 / 实测**
- 编译 0 错误 0 警告；营地生成 3 次引用 20 个、空 0；EditMode 222 过，3 个失败仍是队友叉子测试。
- Play 整圈：走近餐车显示"按 E 出发"，面板里没有出发按钮 → 按 E 进战斗 → 餐车被打爆"失败 / 本局获得 猫币 5 / 按 R 回营地" → 回营地，人在篝火旁 (-1.5, -1.5)，timeScale 1。Console 无报错。测试存档已删。

---

## 2026-12-19 · T028b 篝火按 E 升级

**做了什么**
- `CampTuning` 加"营地互动距离（格）"= 1（🟡）。
- 新 `Scripts/Camp/CampStation.cs`：能互动的地点（离碰撞框 ≤ 互动距离时头上显示提示，`Used` 事件），c 的餐车也用它。
- `CampPlayerInput`：E 打开 / 关闭面板，Esc 关闭；面板开着人不能动。
- `CampMenu`：面板开 / 关；猫币放左上角常显。`CampSceneBuilder`：篝火加站点和"按 E 升级"提示，面板标题"篝火"、半透明底板、"重置存档"缩小放右下角。"出发"按钮先保留（T028c 去掉）。

**审查 / 实测**
- 编译 0 错误 0 警告；营地生成 3 次引用 17 个、空 0；EditMode 222 过，3 个失败仍是队友叉子测试。
- Play：离篝火远按 E 没反应、提示不显示；走近显示"按 E 升级"，按 E 打开面板、提示隐藏、人走不动；Esc 关掉后又能走。截图：提示看得清，面板布局正常。Console 无报错。

---

## 2026-12-19 · T028a 营地能走动

**做了什么**
- `CampTuning` 加营地宽 / 高（16 × 12，🟡，重新生成营地场景生效）。
- 新 `Scripts/Camp/CampPlayerInput.cs`：营地里只读 WASD 走 + 空格冲刺（不用战斗的 `PlayerInputReader`）。
- 新 `Scripts/Core/FixedAreaCamera.cs`：斜 45° 固定镜头，铺满一块矩形（营地用）。
- `CampSceneBuilder` 生成地面、四面墙、篝火（中间橙色方块）、餐车（右下深色方块）、人物；原来的菜单画布先隐藏（T028b 改成篝火面板）。`PrototypeSceneBuilder` 只把几个辅助方法改成 `internal` 给营地复用。

**审查 / 实测**
- 编译 0 错误 0 警告；营地生成 3 次引用 10 个、空 0；战斗场景 275 / 0；EditMode 222 过，3 个失败仍是队友叉子测试。
- Play（16:9）：营地四角在画面 x -0.03～1.03、y 0～1（铺满，左右各裁一点）；往左走停在 x -7.5、往右上停在 (7.5, 5.5)，墙挡住；Console 无报错。
- 这一步营地里暂时不能升级 / 出发（T028b、c 恢复）。

---

## 2026-12-19 · T027d 输了回营地 + 结算显示本局猫币

**做了什么**
- `GameOverScreen`：结算多一行"本局获得 猫币 x"（读 `RunCoins.Earned`）；失败提示"按 R 回营地"→ 加载 `Camp`；通关提示"按 R 重新开始"→ 照旧重开战斗场景。换场景前恢复 `timeScale = 1`。
- 生成器 `CreateGameOverScreen` 加"Run Coins"文字和引用。
- **营地 T027a～d 全部完成**：营地 → 出发 → 赚猫币 → 输了回营地 → 升级 → 再出发，整圈能走通。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 275 个、空 0 个；EditMode 222 过，3 个失败仍是队友叉子测试。
- Play：净化 2 个（过 1 站）后餐车被打爆 → "失败 / 本局获得 猫币 5 / 按 R 回营地"，存档 5；按 R → 进营地，timeScale 1，营地显示猫币 5。截图布局正常。Console 无报错。测试存档已删。

---

## 2026-12-19 · T027c 营地升级在局里生效

**做了什么**
- `CampTuning` 加 4 个每级数值（玩家血 +1 格、速度 +10%、车血 +20、武器伤害 +10%，🟡）。
- `Scripts/Camp/CampBonuses.cs`（纯算加成）、`Scripts/Camp/CampUpgradeApplier.cs`（"Run" 物体上，`DefaultExecutionOrder(-200)`，开局读一次存档并设置）。
- 小入口：`PlayerHealth` / `TruckHealth.SetBonusMaxHealth`（开局和复活都按加成后的最大血）；`PlayerMovement.SetUpgradeSpeedMultiplier`（和蓄力 / 推人的减速相乘，互不覆盖）；`WorkshopWeaponController.DamageMultiplier`；`MonsterSkillTarget.ReceiveDamage` 对玩家武器来源乘倍数（含流血）。没动队友的武器包。
- 生成器接好；新测试 `CampBonusesTests`。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 272 个、空 0 个；EditMode 222 过，3 个失败仍是队友叉子测试。
- Play：存档（血 2 级、车 1 级、速度 1 级、伤害 3 级）→ 玩家 7/7、车 120/120、速度 ×1.1、武器打团子 10 → 13；存档全 0 → 5/5、100/100、×1、10 → 10。Console 无报错。测试存档已删。

---

## 2026-12-19 · T027b 营地场景（菜单）

**做了什么**
- 新场景 `Scenes/Camp.unity`，生成器 `MMF/Build Camp Scene`（`CampSceneBuilder`）：标题"营地"、猫币、4 行升级（玩家血量 / 移动速度 / 餐车血量 / 武器伤害：等级 x/3、价格、"升级"按钮，不够钱或满级变灰）、"出发"（进 Prototype）、"重置存档"。营地用标准 uGUI 按钮（`EventSystem` + `InputSystemUIInputModule`），战斗场景不变。
- `CampSave` 加 4 个等级；`CampTuning` 加"升级价格"列表（默认 5 / 10 / 20，几个就是几级）；`Scripts/Camp/CampUpgrades.cs` 升级规则（纯 C#）；`Scripts/UI/CampMenu.cs` 菜单（每次买 / 重置马上存盘；编辑器里改数值会刷新）。
- **Build Settings**（用户同意）：Camp 第 0、Prototype 第 1。
- 新测试 `CampUpgradeTests`。

**审查 / 实测**
- 编译 0 错误 0 警告；营地生成 3 次引用全不为空；战斗场景生成 3 次引用 267 个、空 0 个；EditMode 216 过，3 个失败仍是队友叉子测试。
- Play 营地：存档 30 猫币 → 玩家血量升 2 级、餐车血量升 2 级 → 猫币 0、按钮全灰、存档一致；重置 → 全 0；出发 → 进战斗场景正常。截图布局正常。Console 无报错。测试存档已删。

---

## 2026-12-19 · T027a 存档 + 局里赚猫币

**用户决定**：做营地（GDD §5.13）：输了回营地花猫币永久升级；赢了先不回营地。拆成 T027a～d。

**做了什么**
- `Scripts/Camp/CampSave.cs`：存档（现在只有猫币），JSON 存在 `persistentDataPath/camp.json`；先写临时文件再替换；文件不存在 / 坏了 → 空存档 + 警告。
- `Scripts/Camp/RunCoins.cs`：净化 +1、过站 +3、难站再 +2；失败或通关时把这局的猫币加进存档，只存一次（`DefaultExecutionOrder(-100)` 保证最后一站的奖励在通关结算前算上）。
- `Scripts/Data/CampTuning.cs` + `CampTuning.asset`："营地"数值组 3 个值。
- `Scripts/UI/CoinLabel.cs`：顶部"已净化…"下面一行"猫币 x"。
- 生成器接好；新测试 `CampSaveTests`。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 267 个、空 0 个；EditMode 209 过，3 个失败仍是队友叉子测试。
- Play 模拟 3 站（普通 → 难 → 普通）：猫币 4 → 15 → 19，顶部显示一致；通关后存档 = 19；再让餐车被打爆，存档还是 19（没有重复存）。Console 无报错。测试完删掉了测试存档。

---

## 2026-12-19 · T026 数值窗口加搜索

**做了什么**
- `TuningWindow`：最上面加搜索框（Unity 自带 `SearchField`，× 清空，Ctrl+F 跳到搜索框）。组名对上 → 整组显示；不然只显示名字里有搜索文字的数值，组自动展开，没对上的组隐藏；都没有 → "没有找到"。搜索时不改组原来的展开 / 折叠。取标签的代码抽成 `GetDisplayName`，画和搜共用。

**审查 / 实测**
- 编译 0 错误 0 警告；EditMode 205 过，3 个失败仍是队友叉子测试。
- 实测："镜头" → 只有镜头组；"血" → 怪物 2 个、战斗原型敌人 3 个、玩家血量组、餐车；"zzz" → 没有找到；窗口截图正常。Console 无报错。

---

## 2026-12-19 · T025b 车外固定镜头"铺满"：刚好只看到场地

**用户决定**：车外画面里只要场地，不要看到场地外的深色（方案 A：场地配 16:9，GDD §5.2）。

**做了什么**
- `FollowCamera`（Codex）：车外固定时镜头大小取两个方向里更近的那个（铺满），中心就是场地中心，不再为背包栏留位置；比例不同时两边平均切掉一点场地。
- `CameraTuning`（Codex）：标签改成"固定镜头四周多看（格）"，默认 0。
- `MapTuning.cs` 默认场地高 20 → 22（Claude 直接改一行）；`MapTuning.asset` 改成 28×22。
- Game 窗口改成 16:9（编辑器设置）。打包默认本来就是 1920×1080，没改 ProjectSettings。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 260 个、空 0 个；EditMode 205 过，3 个失败仍是队友叉子测试。
- Play（16:9）：车外时场地四角在画面 x -0.01～1.01、y 0～1，画面里只有场地（左右各切掉约 0.14 格）；回车里正常拉近；不勾"车外镜头固定"时跟随镜头照旧。Play 无报错。
- Codex 指出：窗口比例 1.46 时是左右各切掉约 2.6 格（说明书写反了），按"铺满"规则这是对的。

---

## 2026-12-19 · 场地 28×20 + 场地外深色（Claude 直接改）

**用户决定**：场地太宽、看不出边，按 Claude 建议改成 28×20、四周留边 1、场地外深色（GDD §5.2）。

**做了什么**（每处一行，属于极小改动，Claude 直接改）
- `MapTuning.cs` 默认场地 32×18 → 28×20；`MapTuning.asset` 改成 28×20 并提交。
- `CameraTuning.cs` "固定镜头四周留边"默认 0.5 → 1（`CameraTuning.asset` 里还有用户本地调的值，没提交；本地已设 1）。
- 生成器：相机背景色从和地面一样的暗绿 (0.22, 0.32, 0.29) 改成深色 (0.1, 0.12, 0.13)。

**实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 260 个、空 0 个。
- Play 截图：场地四周一圈深色边界清楚，场地左右铺满（Game 窗口比例 1.46 时场地占画面 x 0.03～0.97），人和怪比 40×20 时大很多。Play 无新报错。

---

## 2026-12-19 · T025 车外固定镜头拍下整个场地

**问题**：车外镜头固定在场地中间，但镜头大小被限制在"刚好装下场地高度"，40 格宽的场地左右只拍到 21～25 格，人往两边跑就出画面。用户选方案 A：固定镜头拉远拍全场（GDD §5.2 已改）。

**做了什么**
- `FollowCamera`：车外 + "车外镜头固定"时，自动算出装下整个场地（加四周留边、扣掉底部背包栏）需要的镜头大小，对准场地中心并往上挪出背包栏；比场地大的方向不再被边界夹坏。进出车的拉近拉远、滑动照旧；跟随模式和车里镜头不变。
- `CameraTuning`："镜头"组新增"固定镜头四周留边（格）"，默认 0.5 🟡。

**审查 / 实测**
- 编译 0 错误 0 警告；EditMode 205 过，3 个失败仍是队友叉子测试。
- Play（场地 40×20、Game 窗口比例 1.46）：车外时场地四角在画面 x 0.01～0.99、y 0.29～0.80，背包栏占底部 0.09，全在画面里，人在左下角也看得到；回车里镜头恢复（正交大小 4.9）；取消"车外镜头固定"后跟随镜头和原来一样（场地下边缘停在背包栏上面）。Play 无报错。

---

## 2026-12-19 · T024d 第几站 HUD + 过站清掉掉落物

**做了什么**
- `PurifyProgressLabel`：顶部改成"已净化 x/5　第 X/3 站"，开始新站时刷新。
- 新增 `Scripts/Run/StationCleanup.cs`：第 2 站起，每站开始时删掉地上的掉落物和正在飞的扔出物品；背包、锅、手上的东西不动。
- 生成器：Run 物体上加 StationCleanup，进度文字接上 RunController。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 260 个、空 0 个。
- EditMode：205 过，3 个失败仍是队友的叉子测试。
- Play：开局"已净化 0/5　第 1/3 站"；打赢选路后"已净化 0/5　第 2/3 站"，地上 5 个掉落物全清掉；再过一站"第 3/3 站"。Console 无报错。
- **一局 3 站 + 路线图（T024）第一版全部完成。**

---

## 2026-12-19 · T024c 打赢一站 → 选路 → 下一站

**做了什么**
- 新增 `Scripts/Run/RunController.cs`：开局随机生成路线图、开始第 1 站；净化够目标 → 暂停（timeScale 0、关操作）、打开路线图；点下一站 → 关图、开始新站、恢复。最后一站打赢 → 显示"通关"。餐车被打爆时关掉路线图（显示"失败"）。
- 每站开始：净化进度归零、目标按普通 5 / 难 6；清掉场上顾客；团子回出生点满血，难站复活时间 ×0.5；第 2 站起玩家回出生点。餐车血、玩家血、背包、锅、武器都不动（全部带走）。
- `PurifyGoal`：目标改由 `StartStation(target)` 设定，不再读 `CustomerTuning`；`CustomerTuning` 删掉旧的"净化目标"（已被路线组的普通 / 难目标取代）。
- `CustomerSpawner.ClearAll()`、`MonsterSpawner.ResetAll()` / `RespawnMultiplier`；`GameOverScreen` 胜利改听 `RunCompleted`，标题"通关"。
- 生成器：加 "Run" 物体并接好引用。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 258 个、空 0 个。
- EditMode 208 个：205 过，3 个失败仍是队友的叉子测试（同 T024a）。
- Play 模拟 3 站：每站打赢 → 暂停、路线图打开、操作关；选路后进度 0/5（难站 0/6、复活 ×0.5）、玩家回出生点、餐车血保留（100→99→98→97）；第 3 站打赢 → 不开路线图，显示"通关"。Console 无报错。
- 中途 Unity 又卡住一次：原因是 Claude 在 Unity 开着场景时从外面还原了场景文件，弹出"外部修改"对话框。以后不在 Unity 开着时还原场景。

---

## 2026-12-19 · T024b 路线图画面

**做了什么**
- 新增 `Scripts/UI/RouteMapView.cs`：全屏路线图，`Show(map)` / `Hide()` / `StationChosen` 事件。列从左到右、连线、普通（浅蓝）/ 难（红）带字；当前站黄框放大；走过的线加粗；下一步能去的绿框、鼠标移上去变白；去不了的点和线变暗；标题"选择下一站"+"第 X/Y 站"。没有 EventSystem，自己读鼠标；暂停（timeScale 0）也能点。走过的站点由画面自己按列记。
- 生成器：HUD 画布上加默认隐藏的路线图画面。还没有任何东西调用 `Show`（T024c 接）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 252 个、空 0 个。
- Play 中用脚本 `Show` 默认图：6 个站点、6 条线、第 1 站 3 个可点；走到第 2 列再 `Show`：只剩 1 个可点，标题"第 2/3 站"；截图检查布局正常。平时 Play 看不到路线图。
- 中途 Unity 卡住（弹出对话框），用户点掉后继续。

---

## 2026-12-19 · T024a 路线图的数据和规则

**用户决定**：一局 3 站 + 路线图（参考《同舟共济》），只有战斗站，过站全部带走，第一版没有奖励；默认数值 Claude 先填（GDD §5.12）。

**做了什么**
- 新增 `Scripts/Run/RouteMap.cs`：随机生成路线图（列、普通 / 难、连线不交叉、每点都有进有出）、当前站点、`CanMoveTo` / `MoveTo`。只用传进来的 `System.Random`。
- 新增 `Scripts/Data/RunTuning.cs` + `RunTuning.asset`："路线"数值组 7 个值（站数 3、中间列 3 点、最后一列 2 点、难站几率 0.4、普通净化 5、难净化 6、难站团子复活 ×0.5，都是 🟡 暂定）。
- 生成器：没有 `RunTuning.asset` 就创建，有就不动。
- 新增 `RouteMapTests`（11 组配置 × 多种子）。
- 审查中修正规则：起点 1 个点要连第 2 列 3 个点，原来写的"最多连 2 条"做不到 → 下一列点多时可以连更多（GDD 已改）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次；改过的"难站几率"重新生成后没被改回；默认图样例：`普通→0,1,2 | 难→0 难→1 普通→1 | 难 普通`。
- EditMode 207 个测试：204 过，3 个失败都是队友的叉子测试（`ForkPiercesBeyondFirstTarget(NormalAttack,3,12)`、`ForkSkewersOnlyLethalHitsAndClearsPreview(NormalAttack)`、`WallStopsPiercingForkAndItsSkewersInOneFrame`），和 T024a 无关（T024a 只加新文件），是合并队友 12-19/20 那批以后就有的，待查。
- 游戏里还看不到变化。

---

## 2026-12-19 · 合并队友 weapon（4 个提交）+ resource&drop（1 个提交）

**内容**（队友写，Claude 审查）
- 武器：刀的连击、终结技、切开反馈；夹子的抓取、拉回、夹碎；伤害数字；工坊战斗反馈；打击音效。
- **冲刺**（进主游戏）：空格，朝移动方向 3 米、0.15 秒、途中不掉血、冷却 1 秒；数值在 `PlayerTuning`（"玩家"组）。改了 `PlayerMovement`、`PlayerHealth`、`PlayerHitReaction`、`PlayerInputReader`、输入文件（加 `Dash` 绑空格）。
- 敌人 AI（`EnemyBrain` 等）、敌人工坊窗口、单独的 `Combat Prototype` 场景（由 `CombatPrototypeBuilder` / `HarvestPrototypeBuilder` 生成）；收割作物和食材掉落只在这个场景里。主游戏的怪物没有 `EnemyBrain`，走原来的逻辑。
- 主游戏数据：团子血 10→50；镜头数值 车里 7 / 车外 30（用户决定用队友的）。`E` 键先尝试收割、收割不了再放进锅（主场景玩家没有 `PlayerHarvest`，所以行为不变）。

**审查 / 实测**
- 没有 Git 冲突；编译 0 错误 0 警告；场景生成 3 次，引用 249 个、空 0 个。
- EditMode 196 个里 193 个通过；失败的 3 个是队友自己的叉子测试（`DemoWeaponTests.Fork*`、`WallStopsPiercingFork...`），在她自己的分支上就不通过。PlayMode 13 个里 12 个通过，失败的是以前就不通过的 `WorkshopMainSceneTests`。都要队友修。
- Play（主场景）：冲刺能用（冲 3 米），夹子照常，"已净化 0/5"正常，没有报错。
- 你本地调的数值（镜头 7 / 15、移动速度 10、装备的武器）合并前暂存、合并后放回，没有提交。

---

## 2026-12-19 · 合并队友 weapon 分支第 4 批（打斗时墙会挡）

**用户决定**："没问题的话 PR 进 main"。

**合并内容**（队友 1 个提交 `fc31490`，23 个文件）
- 武器工具包新增 `CombatWalls`：餐车外壳（含两个门口）和地图边缘会挡住近战、子弹、击退和攻击预览；攻击预览、武器画面的范围线在墙边被截断。
- `MonsterAttack`：怪隔着车墙打不到玩家。`TruckArea` 新增 `CombatWalls`（车壳四块）。`MapBounds` 新增 `PlayableRect`。
- 示范平底锅：打中时镜头震动加强。`DemoWeaponTests` 加了 13 个墙相关测试。

**Claude 处理**
- 冲突 `MapBounds`：队友的 `PlayableRect` 是按 T022c 已经删掉的"背包高度下墙"算的。T022c 以后四面墙都在地图边上 → `PlayableRect = rect`（整张地图）。
- 测试 `DoorCentersAndSideWallsBlockInPrototype` 原来断言"可走范围下沿高于地图下沿"，同样是旧下墙的假设 → 改成"等于地图下沿"（Claude 直接改，1 行）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 249 个、空 0 个；EditMode 131 个测试全部通过。
- Play：平底锅挥砍会朝**鼠标方向**（队友的"跟随瞄准"设定），团子放在鼠标方向 1.5 格处，挥一下被打倒；Play 中没有报错。墙的范围检查：攻击范围 = 整张地图，车壳 4 块。

---

## 2026-12-19 · 合并队友 weapon 分支（示范武器、蓄力叉子 / 平底锅、打击音效）

**用户决定**：接受队友的玩法改动——手里拿武器时**右键 = 武器的第二种攻击**（不再扔；选中食材时右键照样扔）；开局武器从夹子换成**示范平底锅**；蓄力时走路变慢。

**合并内容**（队友 KURO74707 的 4 个提交，140 个文件）
- 队友的武器工具包（`LocalPackages/com.emilycai.ability-studio`）：近战挥砍画面、叉子串住、蓄力弹道、冲击击退等。
- 示范武器 `Data/Weapons/Demo_*`（砧板、叉子、平底锅、刀、夹子），`Audio/` 10 个打击音效，武器工坊的示范武器生成器和音效脚本，`DemoWeaponTests`。
- 我们的脚本：`PlayerInputReader`（右键攻击、蓄力减速、换格取消）、`WorkshopWeaponController`、`WorkshopWeaponView`、`WorkshopAttackPreview`、`Monster`、`MonsterSkillTarget`（新击退方式）。

**Claude 处理**
- 冲突：`WorkshopWeaponView` / `WorkshopWeaponController` 两边都保留——T020 的立起来的子弹 + 影子，加上队友的近战画面和音频监听；`Bind` 合成一个（执行器、时钟、镜头、画面数值、影子图）。
- 没要队友提交的 `CameraTuning.asset`（他调过的镜头数值，还带着已删的视野角），数值文件照旧不进仓库。
- 合并后的两处对接修复（Claude 直接改，各一两行）：
  - `WeaponWorkshopWindow`：还在读 T021 删掉的 `CameraTuning.FieldOfView` → 工坊预览固定用以前的默认 30°。
  - `DemoWeaponTests.ForkInIsolatedPrototype`：T020 以后场景里玩家已经有 `WorkshopWeaponController`（不允许加两个），测试改成"有就用，没有再加"。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 249 个、空 0 个；EditMode 117 个测试全部通过（多了队友的 40 个）。
- Play：背包第 1 格是平底锅；贴着团子按左键，那只团子被打倒（场上目标 6 → 5）；镜头仍是平行。Play 中没有报错。
- 没看：叉子、平底锅挥砍的画面在 2.5D 下的样子（队友的画面可能平贴在地上），等用户试玩。

---

## 2026-12-18 · T023 · 去掉餐车车顶

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `TruckVisual`：不再生成车顶；删掉 `_roof` 材质、`RoofThickness`、车顶的淡入淡出和销毁；`AddBox` 去掉只给车顶用的 `bottom` 参数。四面墙、进车时前墙变透明不变。
- `TruckTuning`：显示名改成"进车时前墙透明度（0 = 看不见）"，字段名和默认值不变（用户调过的值保留）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次（场景里没有车顶相关的东西，生成后的场景文件没提交）；EditMode 77 个测试全部通过。
- Play：餐车外壳 6 段墙、没有车顶；车里两段前墙 alpha 0.15，出车后 1.00。没有新报错。

---

## 2026-12-18 · T022c · 删掉背包栏上沿的看不见的墙；跟随时镜头多往下走

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `MapBounds`：下墙和其他三面一样放在地图边缘外（`rect.yMin - 厚度/2`），整张地图都能走。删掉不再用的 `_bottomMargin`、`_follow`。`BackpackScreenFraction` 保留（车里镜头、跟随下边界在用）。
- `FollowCamera`：只有车外跟随（没勾"车外镜头固定"）时，下边界再往下 `2 × 实际镜头大小 × BackpackScreenFraction`，让地图下边缘露在背包栏上沿。车外固定、车里不变。删掉不再用的 `OutsideSize` 属性。
- 生成器：删给 `_follow` 赋值的那一行。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 249 个、空 0 个；EditMode 77 个测试全部通过。
- Play 车外固定：玩家一直往下走，停在 y = -9.49（下墙在地图边缘 -10）。
- Play 车外跟随（临时复制一份镜头数值：车外 8、不固定，没改用户的数值文件）：走到最下面，背包栏上沿对应的地面正好是 -10.00（地图下边缘），玩家在屏幕高度 0.133 处，背包栏上沿在 0.101。没有新报错。

---

## 2026-12-18 · T022b · 有东西在背包栏后面时变半透明

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新增 `UI/BackpackBarFade`（挂在 Backpack Row 上，`DefaultExecutionOrder(200)`，在立绘转向之后）：每帧把每个启用的 `UprightVisual` 图片包围盒 8 个角投到屏幕，和背包栏在屏幕上的矩形比重叠；有重叠就把 `CanvasGroup.alpha` 往 0.35 🟡 推，没有就推回 1，0.15 秒 🟡 走完。只改 alpha，不动点击。复用数组，不分配垃圾。
- `UprightVisual`：加静态 `Active` 只读列表（`OnEnable` / `OnDisable` 维护）和 `Body` 只读属性。其他不变。
- 生成器：背包栏加 `CanvasGroup` + `BackpackBarFade`，填引用和两个数。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 250 个、空 0 个；EditMode 77 个测试全部通过。
- Play：把一个蘑菇挪到背包栏正中间对应的地面上，15 帧后 alpha = 0.35；挪走后 15 帧回到 1.00。没有新报错。

---

## 2026-12-18 · T022a · 背包栏挪到左下角、缩小

**为什么**：用户说人物常被下面的背包栏挡住，选了组合方案（a 挪到左下角并缩小 → b 有东西在后面变半透明 → c 删看不见的下墙、镜头多留位置）。这是第 1 步。

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 生成器：Backpack Row 锚点和轴心改到左下角，离左、下各 20（参考分辨率 1280×720），整行 `localScale` 0.78（格子高 72 → 约 56）🟡。`BackpackBar` 没改。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 247 个、空 0 个；EditMode 77 个测试全部通过。
- Play（Game 窗口 746×441）：背包栏在左下角；5 个格子中心点 `SlotAtScreenPoint` 依次返回 0～4，格子外返回 -1；`BackpackScreenFraction` 从约 0.122 变成 0.101（下墙、车里镜头跟着新高度）。Play 中没有新报错。

---

## 2026-12-18 · T021 · 镜头改成平行（正交）

**为什么**：用户不要近大远小（12-18 决定）。斜视角、立起来的角色、影子、立体餐车保留。

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `FollowCamera`：`orthographic = true`，`orthographicSize = 镜头大小 × sin(俯角)`，所以"画面中间一列看到的地面 ≈ 镜头大小 × 2"的意思不变。镜头离地面固定 100（技术常量 `CameraDistance`），远裁剪面 200。透视那套计算（`_perspective`、`GroundOffset`、`_distance`）删掉，地图边缘限制换成线性的。进出车、跟随、车外固定都照旧。
- `CameraTuning`：删"镜头视野角"（数值窗口里没有了）。
- 生成器 `CreateCamera`：生成正交镜头。
- `GroundPicker` 不用改。`PanCookingView` 没改：头顶小锅以前一直按场景里留下的 `orthographicSize = 5` 算大小，现在按真正的值算——车里（锅台在车里）大约大 1%，基本不变。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 247 个、空 0 个；EditMode 77 个测试全部通过。
- Play（用户本地数值：俯角 45、车里 7、车外 15、场地 40×20）：车里镜头正交、画面中间一列地面高 13.94 ≈ 7×2；出车后地面高 19.91（车外 15 被场地高 20 限制成 10，整个场地正好一屏）；屏幕中心指到的地面就是镜头对准的点。Play 中没有报错（控制台只有跑测试时武器工坊窗口那条旧报错）。

---

## 2026-12-18 · T020 · 武器子弹抬到身体高度 + 脚下影子

**为什么**：用户说子弹看起来会穿过敌人。查了：命中判定没问题（队友的武器工具按整段路线检查，只看敌人脚下一圈）；是子弹显示成贴地的方块、`sortingOrder = 20` 永远画在最上面，从敌人脚后擦过时在屏幕上划过敌人身体。

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新增 `Data/VisualTuning`（数值窗口"画面"组），只有"子弹高度"，默认 0.4 🟡；Play 中改了，飞行中的子弹也马上变。
- `WorkshopWeaponView`：子弹改用 `UprightVisual.Create` 立起来面向镜头、脚下平铺影子，排序和角色同一套（按地面 Y）；图片再往上抬"子弹高度"。根物体仍在地面判定位置。范围外框不变。
- `WorkshopWeaponController`：加 `_visualTuning`、`_shadowSprite` 两个序列化引用，传给 view。
- 生成器：缺失时创建 `VisualTuning.asset`，并在玩家身上建 `WorkshopWeaponController` 填好引用（以前是 `PlayerAttack` 运行时补加，现在场景里就有，`PlayerAttack` 会直接拿到）。
- 没改 `UprightVisual`、命中判定、`LocalPackages/`。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，两个新引用都不为空、玩家身上只有 1 个 `WorkshopWeaponController`；EditMode 77 个测试全部通过。
- Play：对团子打一发，子弹根物体在地面 (2.00, -7.50)，图片抬高约 0.5（0.4 高度 + 子弹半径），屏幕上高出约 18 像素；SortingGroup order 2，和角色一样。Play 中没有报错。
- 遮挡效果没有截图看，等用户试玩确认。

**遗留**
- 跑测试时控制台有一条 `WeaponWorkshopWindow.cs:108` 的 `MissingReferenceException`（武器工坊窗口开着时测试销毁了 `SkillDefinition`），和 T020 无关，以前就有。

---

## 2026-12-18 · T019a · 一局能赢：净化够顾客就胜利，顶部显示进度

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新增 `Combat/PurifyGoal`：数净化了几个顾客（`Current`）、目标（`Target`，读数值），有 `Changed`、`Completed` 事件（够数时只触发一次）。被打死的顾客不算。
- `CustomerSpawner` 加 `CustomerPurified` 事件，只在顾客净化完成时触发（被打死不触发）。
- `CustomerTuning`（"顾客"组）加"净化几个顾客算赢"，默认 5 🟡。Play 中改了立刻生效。
- 新增 `UI/PurifyProgressLabel`：顶部餐车血条正下方显示"已净化 x/5"，字号和颜色跟血条文字一样。
- `GameOverScreen`：赢或输都显示同一个遮罩，标题写"胜利"或"失败"；先触发的算数，之后不再改。按 R 重开不变。
- 生成器：建 `PurifyGoal`、进度文字，填结束画面的新引用。新增 EditMode 测试 `PurifyGoalTests`（数到目标时 `Completed` 只触发一次）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 245 个、空 0 个；EditMode 77 个测试全部通过。
- Play：开局"已净化 0/5"；真的喂一个顾客，顾客消失后变成 1/5；再补 4 次净化，游戏停住、显示"胜利 / 按 R 重新开始"；胜利后餐车再被打也不会变成"失败"。另开一局把餐车打爆，照旧显示"失败"。没有报错。

---

## 2026-12-18 · 合并队友 12-16 推到 main 的夹子改动

**做了什么**（你决定"用队友的"）
- 队友 12-16 直接往 `main` 推了 `2308729 Update weapon tool and weapons`，只改了夹子技能数据（`main` 上旧名字 `Tongs.asset`，`gameplay` 上已改名 `Skill_Tongs.asset`，同一个 GUID）：攻击方式 `attackMode` 1→0，去掉一段释放、一个额外攻击和 4 个效果。说明里的"武器工具"没有代码改动。
- 把 `origin/main` 合并进 `gameplay`。夹子数据冲突，整份用队友版，只把文件内名字 `m_Name` 改回 `Skill_Tongs`（和文件名一致，避免 Unity 警告）。`gameplay` 上之前对夹子的改动被队友版盖掉。
- 你本地调的夹子伤害 5 合并前存进了 stash（`user local Tongs damage 5 before merging teammate main 12-16`），没有丢；现在夹子伤害是队友版的 2。

**检查**
- Unity 重新导入夹子数据没有错误和警告；Play 里夹子左键打团子 10→8，没有报错。

---

## 2026-12-18 · T018 · 整理：删掉旧的"物品武器挥砍"代码

**做了什么**（Codex 编写，Claude 审查，一次通过；整理任务，行为不变）
- 删除：`Data/WeaponDefinition`、`Combat/WeaponArc`、`Combat/SwingFlash`、`Tests/EditMode/WeaponArcTests`（连同 .meta）。旧平底锅物品删掉后，项目里已经没有任何武器定义，这套代码永远不会执行。数值窗口里空的"武器"组也随之消失。
- `PlayerAttack`：只留"把左键转给武器工坊"的部分（`HasWorkshopWeapon`、`PressWorkshopInput`、`ReleaseWorkshopInput`、`CancelWorkshop`、`TryAttack` → 有工坊武器才 `Press`，否则 false），`Truck` 引用保留给工坊判断"在车里不打怪"。
- `ItemDefinition` 删 `_weapon` / `Weapon`；`PlayerInputReader` 删左键里永远走不到的 `else TryAttack`；生成器删 "Swing Flash" 物体和 `_weapon` 那一行；队友的 `WorkshopMainSceneTests` 只删用到 `Swung` 的两行。
- 物品数据 `.asset` 里残留的 `_weapon: {fileID: 0}` 没删（Unity 会忽略，下次保存这些物品时自动消失）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 239 个（少了 Swing Flash 的 3 个）、空 0 个，场景里没有 Missing Script；EditMode 76 个测试全部通过（少的 11 个是删掉的 WeaponArcTests）。
- Play：车外拿夹子左键打团子，团子掉血（10→5，你本地把夹子伤害调成了 5）；车里左键不掉血；切到别的格子没有工坊武器、`TryAttack` 返回 false。没有报错。

---

## 2026-12-15 · T017c1 · 画面 2.5D ③a：餐车有墙高和车顶，进车前墙和车顶变透明

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新增 `Truck/TruckVisual`：`Awake` 时在 6 段墙下面各挂一个立方体（高 = 车墙高度，往 −Z 方向），在地板上挂一块薄车顶（在墙顶）。跟着 `TruckArea` 的布局走，车长 / 车宽 / 门宽变了也对。进车时下面两段墙（4、5）和车顶在淡出时间内变成设定的透明度，出车变回来；透明时不写深度。
- 新增着色器 `Art/TruckUnlit.shader`（只在 2D 渲染器里画）：按面的朝向给不同亮度（顶面亮、左右侧面暗、前后中间），所以有立体感。
- `TruckArea` 只加了两个只读入口（`Floor`、`Wall(i)`）。生成器：车墙不再有平铺图片（只留碰撞体），加 `TruckVisual` 并填引用。
- `TruckTuning`（"餐车"组）加：车墙高度 1.5（下次 Play 生效）、进车时前墙和车顶透明度 0.15、前墙淡入淡出时间 0.3 秒（都是 🟡）。
- Claude 事先验证过：2D 渲染器里不透明的立体方块会按深度挡住立起来的图片，所以没换渲染器。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 242 个、空 0 个；EditMode 87 个测试全部通过。
- Play：车里能看到后墙和两侧墙的内侧面，前墙半透明；车外是带车顶的车厢，站在车后面的玩家被车挡住一半。没有报错。
- Console 里偶尔有一条 `MissingReferenceException`（`AbilityStudio.Model.SkillDefinition` 已被销毁），跑完测试后出现，来自队友的武器工坊测试，和这次无关。

---

## 2026-12-15 · T017b2 · 画面 2.5D ②b：地上的物品、扔出去的东西立起来

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `UprightVisual.Create(...)`：新的静态方法，建好"Upright（排序组 + UprightVisual）→ Visual Center → 图片"和脚下影子，返回图片。角色（生成器）和物品（运行时）共用这一个方法；生成器里的 `CreateCharacterVisual` 删掉，改成调用它。
- `WorldItem`、`ThrownItem`：不再要求根物体有 `SpriteRenderer`，`Initialize` 时用 `UprightVisual.Create` 建立起来的图片（多了一个影子贴图参数）。扔出去的碰撞大小改成按贴图大小 × 物品大小算（不受镜头倾斜影响）。
- `PlayerBackpack`、`MonsterDrops`：创建物品时不再加 `SpriteRenderer`，多一个 `_shadowSprite` 引用（生成器填 `WhiteCircle`）。场景里的测试蘑菇也改成立起来的。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 239 个、空 0 个；EditMode 87 个测试全部通过。
- Play：地上的蘑菇、丢下的蘑菇和怪肉都立着、脚下有影子；扔出去的蘑菇滑一段后停下变回地上物品。没有报错。
- 没逐个试：撞墙弹回、撞怪弹开、喂顾客、到时间消失（这次没改这些逻辑）。

---

## 2026-12-15 · T017b1 · 画面 2.5D ②a：玩家、团子、顾客立起来，脚下影子

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新增 `Core/UprightVisual`：放在角色的显示子物体上，每帧（镜头跟随之后）转成和镜头同一个朝向，图片下边缘踩在角色脚下的地面点。根物体（刚体、碰撞体）不动。
- 生成器：玩家、团子、顾客都建成"根物体（物理）→ Upright（排序组 + UprightVisual）→ Visual Center → 图片"；脚下加一个平铺的半透明椭圆影子（新占位图 `Art/Placeholder/WhiteCircle.png`）。头顶物品图标、倒地倒计时、顾客的"饿"都挂在立起来的图片上，所以在头顶上方、面向镜头。
- 团子、顾客的图片从根物体挪到子物体：`Monster`、`MonsterAttack`、`Customer` 改成 `GetComponentInChildren<SpriteRenderer>()`（`Awake` 里缓存）；`Monster` 去掉了 `RequireComponent(SpriteRenderer)`。
- 前后遮挡：2D 渲染器 `Renderer2D.asset` 透明排序改成 Custom Axis (0, 1, 0)（由生成器设置）；角色用排序组，按脚底的 Y 排。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 229 个、空 0 个；EditMode 87 个测试全部通过。
- Play：玩家、团子立在地上、面向镜头、脚下有影子；把两只团子放在玩家后面和前面：后面的被玩家挡住，前面的挡住玩家。进出 Play 没有报错。
- 没逐个看：闪白 / 闪橙 / 净化变白 / 倒地压扁的样子、镜头俯角调到 90 时的样子（代码上都没改这些逻辑）。

---

## 2026-12-15 · T017a · 画面 2.5D ①：镜头斜 45° 透视，鼠标指到地面

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `FollowCamera`：从正交镜头改成透视镜头，绕 X 轴斜着往下看。镜头始终看着地面上的一个焦点（车中间 / 地图中间 / 跟随玩家，规则和以前一样），放在焦点的斜后上方。"镜头大小"的意思保持不变：画面正中那一行看到的地面上下 ≈ 大小 × 2，拉近拉远从改正交大小变成改距离。地图边缘按透视后地面上实际看到的梯形来限制。
- 新增 `Core/GroundPicker`：从镜头穿过屏幕点打射线，和地面 z = 0 求交点。`PlayerInputReader.TryGetMouseWorldPosition` 改用它，所以攻击、扔东西、举锅台的瞄准都指到地面上。
- `CameraTuning`（"镜头"组）加：镜头俯角（度）45 🟡（范围 35～90，90 = 以前的正上方）、镜头视野角（度）30 🟡（范围 15～50），Play 中调了立刻生效。
- 生成器：建透视镜头，给一个初始倾斜。

**审查 / 实测**
- 编译 0 错误；场景生成正常，空引用 0 个；EditMode 87 个测试全部通过。
- Play：车里画面斜着看、有透视（车厢上窄下宽）；车外（固定在地图中间）画面四个角对到地面正好是地图边缘，不露出去。屏幕点 → 地面点来回换算，3 个测试点完全一致。没有报错。
- 没有用真鼠标去点（是用代码换算验证的）。
- 已知：图片现在还平铺在地上（T017b 立起来）；"头顶小锅"模式（数值开关关掉时）还用正交算法，T017b 处理。

---

## 2026-12-15 · 合并队友 weapon 分支第 2 次（工坊武器放进背包）

**内容**（队友 EC：`10b1d41`、`69f48af`、`17378ec`）
- 旧的"平底锅"物品和它的 `WeaponDefinition` 删掉了。开局背包里只放武器工坊装备的那把武器（现在是夹子），**选中那一格**时左键才用它攻击。
- 右键变回扔东西，所以又能喂顾客了。
- 可选：主场景里画出武器攻击范围（`WorkshopAttackPreview`，加载配置里的 `_showAttackPreview`）。
- 工坊版平底锅技能 `Skill_FryingPan`（默认没装备）；夹子改名为 `Skill_Tongs`。
- 咒化团子的血从 3 改成 10。
- 用户决定（2026-12-15）：先按队友的做法当默认（🟡 暂定），以后再调细节。

**Claude 合并时改的**（队友没有先合上次的 main，又冲突了）
- `PlayerInputReader`：用队友简化后的右键（只扔东西），保留锅拖放优先、E 放进锅、左键给工坊武器；去掉已删除的 `Interact` / `Cancel` 动作。
- `ItemDefinition`：两边新加的字段都保留（`_feedsCustomer` 和 `WorkshopWeapon`）。
- 生成器：去掉旧平底锅的生成代码，但保留 `LoadItem` 的 `feedsCustomer` 参数。
- 场景用生成器重新生成。

**审查 / 实测**
- Unity 没开，用后台模式：编译 0 错误，EditMode 87 个测试全部通过，生成器跑完没有报错，场景里的空引用和合并前一样（0 个）。**没进 Play 试玩。**
- 用户本地的"卸下武器"改动先存进了 git stash（`user local loadout (unequipped) before weapon merge 2`），没有丢。
- 遗留：旧平底锅的攻击代码（`WeaponDefinition`、`PlayerAttack` 里按物品武器挥锅那段、`WeaponArc` 和它的测试）现在没有物品用了，以后单独整理时删掉。

---

## 2026-11-18 · 合并队友 weapon 分支（工坊武器进主游戏）

**内容**（队友 EC 的 3 个提交：`b0230a8`、`af7937e`、`d04e823`）
- 武器工坊可以"装备给 P1"（`Data/Resources/MMFWorkshopLoadout.asset`，现在装的是夹子 Tongs）。装上以后，主游戏里玩家的左键（武器设了的话还有右键）走工坊武器的技能（`WorkshopWeaponController`），不再用平底锅打；武器占了右键时不能扔东西（也就不能喂顾客）。卸下后恢复背包里的平底锅。
- 怪物加 `MonsterSkillTarget`（受工坊技能的伤害、眩晕、减速、流血）；`PlayerHealth.Heal`；技能包更新、2D 技能试玩场景 `_Sandbox/Playground2D`。
- 用户决定（2026-11-18）：合并后**保持装着夹子**。

**Claude 合并时改的**（weapon 分支是从旧 main 开出来的）
- `PlayerInputReader` 冲突：保留我们的锅拖放左键优先、E 放进锅，加上工坊武器的左右键；删掉队友版本里对已删动作 `Interact` / `Cancel` 的订阅（T014d 删了，留着会在运行时报错）。
- `WorkshopWeaponController`：删掉两处 `PlayerInteractor.Cooking`（旧煎菜窗口，T014d 已删，新版煎锅不锁玩家），否则编译不过。
- `Prototype.unity` 冲突：用生成器的版本。队友改的只是"失败"文字的自动缩放最大字号（40 → 72），这个文字没开自动缩放，看不出区别，所以没搬进生成器。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 222 个、空 0 个；EditMode 87 个测试全部通过（多了队友的 3 个）。
- Play：装着夹子打团子能掉血；进出 Play 没有报错。
- **队友的 PlayMode 测试 `WorkshopMainSceneTests` 失败**：测试里临时做的圆形攻击，攻击圈落在玩家自己身上（不在瞄准点），所以打不到 2 格外的目标。这段在技能包里，和我们的代码无关，合并前后都一样，需要队友看。
- 技能包自己的测试（`LocalPackages/com.emilycai.ability-studio/Tests`）没有在本项目跑（包没有设成可测试）。

---

## 2026-11-18 · T016 · 餐车长、宽、门宽放进数值窗口（下次 Play 生效）

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `TruckTuning`（数值窗口"餐车"组）加：车长 12、车宽 7、门宽 2（都是下次 Play 生效）。
- `TruckArea` 删掉组件上的 `_size` / `_doorWidth`，改从 `TruckTuning` 读，`Awake` 里摆好地板、6 段墙、2 个挡怪物的门（门始终在上下墙正中间）。值太小时自动夹住：车至少 4 × 3，门宽在 1.02 和"车长 − 2 × 墙厚"之间，不报错。
- `FryingStation` 加 `_truck` 引用，`Start` 时放到车内左上角那一格，之后照常能搬。
- 生成器填两个新引用；编辑模式下照旧按数值文件摆车。`TruckTuning.asset` 补上了 3 个默认值。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 222 个、空 0 个；84 个测试全部通过。
- Play 里分别用 12 × 7 门 2（默认）、16 × 9 门 3、8 × 5 门 2 各进一次：地板、墙、门的大小和位置都对，门在上下墙正中间，锅台在新车左上角，车头 / 车尾点跟着变；没有报错。测完已改回 12、7、2。
- 没有逐个手动走一遍"玩家进出门 / 怪物进不来 / 放置预览"，因为这些都用的是同一套墙、门和 `InteriorRect`，数据已经核对过了。
- 已知：车放得很大时，可能盖住原来的怪物 / 顾客出生点或蘑菇，这次没处理（按任务说明）。

**怎么试玩**
1. `MMF → 数值` →"餐车"组，改"车长""车宽""门宽"。
2. 按 Play：车按新大小出现，门在上下正中间，锅台在左上角。
3. 改回 12、7、2 就恢复原样。

---

## 2026-11-18 · T010b · 顾客 2：把煎熟的食物扔到顾客身上 = 喂

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `ItemDefinition` 加"能喂顾客"开关（`FeedsCustomer`）；生成器给煎怪肉、煎蘑菇、煎怪物手臂、煎怪物腿打开（已有的物品资源也设上），其他都是关。
- `ThrownItem`：碰到障碍时，如果最近碰到的是顾客、东西能喂、`Customer.TryFeed()` 成功 → 扔的东西直接消失（不掉地上、不弹开）；否则照旧弹开。顾客引用在 `Initialize` 时和怪物碰撞体一起缓存。
- `Customer`：`TryFeed()` 只接受一次，停掉 `Monster`、`MonsterAttack`（正在蹲的也取消）、`MonsterTargeting`、`MonsterTruckRoutine`，关掉碰撞体和刚体（不挡路、打不到、扔的东西穿过）；在"吃完几秒消失"内从自己的颜色变成白色，然后发 `Purified`。
- `CustomerSpawner`：死亡和净化都走同一个 `RemoveCustomer`（空出名额、`Destroy`）。
- `CustomerTuning`：吃完几秒消失 1（🟡）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 220 个、空 0 个；84 个测试全部通过。
- Play（脚本在顾客旁边生成扔出去的东西）：生蘑菇打中顾客 → 弹开落地、顾客照常；煎蘑菇 / 煎怪肉打中 → 东西消失，顾客碰撞关闭、攻击停止、颜色由粉变白，约 1 秒后消失，之后又来新顾客；煎蘑菇打中团子 → 照样弹开。进出 Play 没有报错。
- 没直接测到"吃完那 1 秒里再扔的东西穿过去"（第二个东西到的时候顾客已经消失），但碰撞体已关闭，`ThrownItem` 会跳过关闭的碰撞体。

**怎么试玩**
1. Play，打团子捡蘑菇 / 怪肉，进车煎好（煎蘑菇进背包）。
2. 出车，选中煎蘑菇，按住右键对着粉色顾客蓄力、松开扔过去：扔中后顾客停下、变白、1 秒后消失。
3. 扔生的东西打中顾客：弹开，顾客照样来打你。

---

## 2026-11-18 · T010a · 顾客 1：顾客出现（还不能喂）

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 顾客 = 一种怪物：用和团子同一套组件（追人、去车头车尾、打车、打人、被打、被挤开），自己的数值文件 `Data/Monsters/Customer.asset`（默认和团子一样，橙色），不挂掉落；标记组件 `Combat/Customer`；头顶世界空间文字"饿"。
- `Combat/CustomerSpawner`：2 个出生点（车中心 (-6, -7.5)、(6, -7.5)）轮流；开局 15 秒来第 1 个，之后每 15 秒 1 个，最多 3 个；满员时计时清零，空出名额后再等一个间隔。生成器建一个停用的模板，出生时 `Instantiate`；死了 `Destroy`、不重生。
- `Data/CustomerTuning`（数值窗口"顾客"组）：开局几秒来第一个 15、每隔几秒来一个 15、场上最多几个 3。
- 生成器：把"建一只怪物"抽成 `CreateMonster` 给团子和顾客共用（团子结果不变）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 218 个、空 0 个；84 个测试全部通过。
- Play（加速）：约 15 秒出第 1 个，之后陆续到 3 个后不再出；右边出生的顾客也会走过去；打死 → 消失、不掉东西，过一个间隔又来新的。"饿"字显示正常。进出 Play 没有报错。
- 观察到：
  - **玩家也是橙色方块**（`(1, 0.69, 0.24)`），和顾客 `(1, 0.6, 0.15)` 很难分。用户选了**粉色**：Claude 把 `Customer.asset` 的颜色和生成器默认值改成 `(1, 0.45, 0.75)`（极小改动），GDD 同步。
  - 团子挤在车尾下方时，顾客会被堵在后面不动（原有的"怪多了挤在一起先不管"问题）。

---

## 2026-11-18 · T015b ·【试验】锅的画面显示时按 E 放进锅（不写进 GDD）

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `MMFControls.inputactions` 加回一个按钮动作 `PlaceInPan`（E）；生成器 `requiredActions` 加上它。
- `PlayerInputReader` 订阅它 → `PanDragInput.TryPlaceSelected()`：锅的画面（右边窗口或头顶小锅）显示时，把背包选中格放 1 个进锅（`TryPlace` 成功才扣）；锅里有东西 / 选中空格 / 不能煎 → 头顶"x"。画面没显示时什么都不做。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 201 个、空 0 个；84 个测试全部通过。生成器只改了动作名单，场景无实际变化，已还原。
- 第一次生成场景时编辑器正在 Play（可能是用户在试玩），场景在 Play 中被重建，`PanCooking` / `PanCookingView` 刷了 100 条空引用报错；Claude 停了 Play、重新打开场景、在编辑模式下重新检查，全部正常。以后检查前先确认没有在 Play。
- 按 E 的 Play 测试没做（不抢用户正在用的 Unity 窗口），留给用户试玩确认。

**怎么试玩**
1. Play，捡蘑菇，用 1–5 / 滚轮选中蘑菇那一格，走到锅台旁边，按 E：蘑菇进锅。
2. 锅里有东西时再按 E，或选中平底锅按 E：头顶出现"x"。

---

## 2026-11-18 · T015 ·【试验】锅的画面改到屏幕右边（不写进 GDD）

**做了什么**（Codex 编写，Claude 审查，第 2 轮通过）
- `CookingTuning`：新开关"锅画面在右边（试验）"（默认开，Play 中切换立刻生效）。
- 场景里有两套锅画面，各一个 `PanCookingView`：头顶的世界空间小锅（原来的），和背包栏 Canvas 上的右边窗口（屏幕右 1/3、从上到下、深色背景、锅 280 像素在正中间，排在背包栏下面一层）。`PanCookingView` 新增 `HitRect`（右边模式是整个窗口）、`PanRect`、`Food`、`EventCamera`、`IsVisible`（开关选中的那套 + 在范围内或被举着）。
- `PanDragInput` 对当前显示的那套画面做判断：右边模式下整个窗口都算"锅的画面"（左键不举锅台、不攻击）；背包格和窗口重叠时背包格优先；切换画面时取消正在进行的拖动。
- 第 2 轮：删掉 Codex 加的"兼容旧场景"代码（场景每次都重新生成，用不到）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 201 个、空 0 个；84 个测试全部通过。
- Play：靠近锅台 → 右边窗口出现、头顶小锅不出现；从背包拖进右边的锅 → 开始煎；开关关掉 → 回到头顶小锅，再打开 → 回到右边；走远 → 窗口收起，锅照样在煎。进出 Play 没有报错。
- 没测到：右边窗口里划动翻面、窗口里点左键不举锅台——模拟鼠标需要 Unity 在前台，测试时被切到后台了。代码和头顶小锅走同一条路，留给用户试玩确认。
- 观察到：车里镜头固定在车中间，右边 1/3 窗口会**挡住车厢右边一块**；背包栏第 4、5 格压在窗口上（背包格在上层，能正常用）。

**怎么试玩**
1. Play，捡蘑菇，进车走到锅台旁边：屏幕右边 1/3 出现锅的窗口，用 WASD 照样能走。
2. 从背包栏把蘑菇拖进右边的锅，等"翻！"，划一下翻面，再划一下煎好。
3. `MMF → 数值` →"煎锅"→ 关掉"锅画面在右边（试验）"，回到头顶小锅对比。

---

## 2026-11-18 · T014d · 删掉旧版煎锅（E 键 + WASD 按字母煎）

**做了什么**（Codex 编写，Claude 审查 + 1 处小改，一次通过）
- 用户试玩新版说好玩，删旧版：删除 `UI/FryingPanel`、`Cooking/FryingSequence`、`Tests/EditMode/FryingSequenceTests`（连同 `.meta`）。
- `PlayerInteractor` 只剩搬锅台（举起 / 放下 / 预览 / 倒地放下），`CanDrop` 只看是否举着；`PlayerInputReader` 去掉 E / Esc / 煎用 WASD 的订阅和"正在煎"时禁用 1–5、滚轮的判断；`PlayerDowned` 去掉退出煎菜。
- `PanCooking` 去掉和旧版并存的部分（`_legacyInteractor`、旧批量拿回、`ContentsChanged` 同步），`PanCookingModel.SetExternalContents` 删除；`FryingStation` 只剩显示锅里小方块的 `SetContents(item)`（只在物品变化时刷新）、`BurntItem`、`InRange`、`SetCarried`。
- `CookingTuning` 删掉"一次放几个""每轮几个字母""每轮几秒"；`CookingTuning.asset` 没动（多出的旧字段不影响）。
- `MMFControls.inputactions` 删掉 `Interact`、`Cancel`、`FryW/A/S/D`；生成器不再建旧画面。美术资源一个没删（锅图新版在用）。
- GDD §5.5.1 已改成只有新版 + "搬锅台"，其他提到旧版的地方一起改了。

**Claude 的小改**：`PlayerBackpack.TakeSelected` 只有旧版用，删掉。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 187 个、空 0 个；84 个测试全部通过（删掉 23 个旧版测试）。全项目 grep 不到旧版的名字（`Assets/Settings/InputSystem_Actions.inputactions` 是 Unity 自带的默认输入文件，不是我们的）。
- Play：拖进锅、锅台小方块显示、划第 1 次翻面、不翻会焦；第 2 次翻 → 煎蘑菇进背包（模拟鼠标时 Unity 被切到后台，这一步改用直接调用验证）；E / Esc 没反应；左键举起锅台（举着时不能丢）、再点放下。进出 Play 没有报错。

---

## 2026-11-18 · T014c2 · 新版煎锅 3b：鼠标划一下翻面、煎好进背包

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `UI/PanDragInput`：在小锅上按下左键（按在哪都行）→ 记录鼠标路线（每帧"上一帧 → 这一帧"的线段和食物在屏幕上的矩形做相交判断，划得快也算）→ 松开时如果路线碰到过食物、且从按下到松开移动了"最短划动距离"（组件字段，小锅宽度的 0.15，界面手感参数）→ `TryFlip`。
  - 没到 3 秒、空锅、焦土、`Holding` 时划：没反应。原地点一下、路线没碰到食物：不翻。
  - 第 2 次翻 = 煎好：进背包；放不下 → `PutBackCooked` 留在锅里（`Holding`）+ "x"，之后能拖回。
  - 按在食物上开始、松开在背包栏格子上 = 拖回（T014c1）；按在锅里非食物处开始、松开在背包栏 = 什么都不做。
  - 跟着鼠标的图标：从锅里拖时只在鼠标离开小锅以后才显示；从背包栏拖进锅时照旧一直显示。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 197 个、空 0 个；107 个测试全部通过。生成器没改，场景只有重新生成的编号变化，已还原。
- Play（脚本模拟鼠标，放慢时间）：3 秒前划 → 没反应；可以翻以后原地点、划偏 → 不翻；一帧从食物左边跳到右边 → 翻面进第 2 面；第 2 次划 → 煎蘑菇进背包；背包满时第 2 次划 → 留在锅里（`Holding`）+ "x"，再划没反应；焦土划 → 没反应；在锅里划时图标不出现，划出小锅才出现，拖到背包栏 = 拿回。在小锅上按左键都没有举起锅台。进出 Play 没有报错。
- 测试备注：脚本模拟鼠标需要 Unity 窗口在前台（`Application.isFocused`），而且偶尔会丢一次按下，重做就正常。

**怎么试玩**
1. Play，捡蘑菇，进车走到锅台旁边，把蘑菇从背包栏拖进小锅。
2. 等进度环转满、食物闪"翻！"，在小锅上按住左键划过蘑菇再松开：翻面。
3. 再等 3 秒，再划一下：煎蘑菇进背包。
4. 不翻的话，最后 2 秒冒烟闪红，然后变焦土，拖回背包拿走。

---

## 2026-11-18 · T014c1 · 新版煎锅 3a：鼠标从背包拖进锅、从锅拖回背包

**做了什么**（Codex 编写，Claude 审查 + 两处小改，一次通过）
- 新脚本 `UI/PanDragInput`（挂在玩家上）：小锅显示时，在背包栏某格按住左键 → 半透明物品图标跟着鼠标 → 在小锅上松开 = `TryPlace`，成功才从那一格扣 1 个（选中格不变），失败显示"x"。在小锅里按住食物拖到背包栏松开 = 先查背包放得下（`BackpackModel.CanAdd`）再 `TryTakeBack`；放不下显示"x"，锅里照样煎。在别处松开什么都不发生。倒地 / 输入关掉 / 小锅隐藏时取消拖动。
- 左键优先级：`PlayerInputReader` 的左键处理开头先问 `PanDragInput.TryHandlePress`，鼠标在小锅或背包格上（小锅显示时）就不举锅台、不攻击。
- `BackpackModel`：`TryAdd` 抽出"找能放的格子"，新增 `CanAdd`、`TryTakeOne(slot)`（`TryDrop` 改用它），加了测试。`BackpackBar`：`SlotAtScreenPoint`。
- `PanCooking` 新增 `Flipped` 事件；`PanCookingView` 只在翻面事件时播翻面动画，直接拿回时食物直接消失（T014b 的遗留问题）。
- 生成器：背包栏 Canvas 上建拖动图标、挂 `PanDragInput`、填引用。

**Claude 的小改（极小改动，未再派 Codex）**
- `BackpackBar.cs`：Codex 写进了 1 个 CRLF，改回 LF（BOM 和原来一样保留）。
- `PanCookingView.cs`：GDD 写"举着锅台时……画面跟着锅台"，但举起后锅台在头顶 1.65 格、超出互动距离 1，小锅被隐藏了（T014b 的问题）。改成"在互动距离内，或锅台正被这个玩家举着"就显示。
- `PanDragInput.cs`：退出 Play 时 `OnDisable` 访问已销毁的图标报 `MissingReferenceException`，加了空判断。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 197 个、空 0 个；107 个测试全部通过。
- Play（脚本模拟鼠标）：拖蘑菇进锅 → 开始煎、背包少 1 个、选中格不变；锅里有东西再拖 → "x"、背包不变；拖回 → 回背包、没有翻面动画；背包满拖回 → "x"、锅里照样在煎；在小锅 / 背包格上按左键不举锅台，在别处按照样举起 / 放下；举着锅台时小锅跟着显示、也能拖进去；旧版 E 键照常能煎。进出 Play 没有新报错。
- 旧版 `FryingPanel.Close` 在"旧版煎到一半时退出 Play"会报 `MissingReferenceException`，是原有问题，T014d 删旧版时一起消失。

**怎么试玩**
1. Play，捡一个蘑菇，进车走到左上角锅台旁边，上方出现小锅。
2. 从屏幕下面的背包栏按住蘑菇那一格，拖到小锅上松开：蘑菇进锅，开始转圈。
3. 从小锅里把蘑菇拖回背包栏：回到背包。（翻面要等 T014c2。）

---

## 2026-11-18 · T014b · 新版煎锅 2：锅台上方的小锅画面 + 4 个提示

**做了什么**（Codex 编写，Claude 审查，第 2 轮通过）
- 新脚本 `UI/PanCookingView`（挂在锅台上）：锅台上方 3×3 的世界空间 Canvas（锅、食物、进度环、"翻！"、3 个烟）。玩家在互动距离内显示，走远隐藏（锅照样煎）。只听 `PanCooking.StateChanged` 切状态；进度环、闪烁、冒烟在 `Update` 里算。
  - 熟度进度：煎的时候径向进度环；可以翻：食物脉动 + "翻！"；快焦：最后 N 秒闪红 + 冒烟；翻面：纵向压扁再弹回（"翻面动画几秒"），第 1 次翻到一半变深色，第 2 次翻完消失。
  - 第 2 轮修正：小锅始终完整显示在画面里（默认锅台正上方，越界就只在那个方向挪回来，不压背包栏；镜头太近放不下时等比缩小）；给这个 Canvas 加 `CanvasScaler`（`dynamicPixelsPerUnit` 4），"翻！"字更清楚。
- `CookingTuning`：快焦提示提前几秒 2（🟡）。生成器建画面、填引用。
- 第 2 轮第一次用 `codex exec resume --last` 时 Codex 是只读的（resume 不带沙箱参数），改用 `-c sandbox_mode="workspace-write"` 重跑。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 189 个、空 0 个；105 个测试全部通过。
- Play（脚本调用 + 放慢时间截图）：走近出现、走远消失；进度环转满 → 闪 + "翻！" → 翻后变深色 → 最后 2 秒闪红冒烟 → 焦土色。锅台在默认位置（车左上角）时小锅完整显示在画面左上角（会盖住锅台和旁边的玩家）。Console 没有报错。

**遗留**
- 直接拿回锅里东西（`ReadySecond → Empty`）也会播翻面动画，T014c 接上拿回操作时处理。

---

## 2026-11-18 · T014a · 新版煎锅 1：锅台自己管煎的规则

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新的纯 C# 规则 `Cooking/PanCookingModel`：状态 `Empty → CookingFirst → ReadyFirst → CookingSecond → ReadySecond → 煎好（吐出 FryingResult）`；可以翻以后超时 → `Burnt`（焦土留在锅里）；`Holding`（煎好放不进背包 / 旧版留下的东西，只能拿回）。操作 `TryPlace`、`TryFlip`、`TryTakeBack`、`PutBackCooked`、`Tick`，事件 `StateChanged`。
- 新组件 `Cooking/PanCooking`（挂在锅台上）：每帧推进计时（被举着也照样煎），用 `FryingStation.SetContents` 更新锅里的小方块。和旧版并存：`FryingStation` 加了 `ContentsChanged` 事件，旧版改锅里东西时新版同步成 `Holding`/`Empty`；旧版在煎时新版操作一律失败。
- `CookingTuning`：每面煎几秒 3、可以翻以后几秒焦 5（🟡，每面开始时读取）。
- 生成器：锅台加 `PanCooking`、填引用。新测试 `PanCookingModelTests`（12 个）。
- Claude 小改动：`CookingTuning.cs` 工作区是 CRLF，统一成 LF。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 179 个、空 0 个；105 个测试全部通过（93 + 12）。
- Play（脚本调用）：放蘑菇 → 2.6 秒时翻失败 → 3 秒后翻成功 → 再 3 秒翻 → 得到煎蘑菇、锅空；再放一个不翻 → 9 秒后变焦土（锅里小方块变焦土色），焦了翻不了，拿回得到焦土。旧版 E 键照常进入煎的画面，这时新版放不进去；旧版退出后新版能拿回蘑菇。Console 没有报错。
- 这一步还没有画面和鼠标操作（T014b、T014c）。

---

## 2026-11-18 · T013b · 武器工坊：改了就自动保存

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `WeaponWorkshopWindow`：窗口开着时用 `EditorApplication.update` 每 0.3 秒检查列表里的武器，dirty 就 `AssetDatabase.SaveAssetIfDirty`（只存 `Data/Weapons/` 下的）；切换武器、关窗口时也立刻存一次。所以在武器工坊或 EC 的技能画板里改（窗口开着时）都会自动存盘。工具栏加了小字"改了自动保存"。EC 检查器里的"保存技能"按钮保持原样。

**审查 / 实测**
- 编译 0 错误 0 警告；93 个测试全部通过。
- 改夹子冷却 1 → 2.5：2 秒内 `Tongs.asset` 里变成 2.5、不再 dirty；改回 1 后文件和 EC 原版完全一样；不改时文件修改时间不变（不会反复写）。Console 没有报错。

---

## 2026-11-18 · T013 · "武器工坊"窗口：调队友技能工坊做的武器

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新的独立编辑器程序集 `Assets/_MMF/Editor/WeaponWorkshop/`（`MMF.Editor.WeaponWorkshop.asmdef`，只引用 EC 的 `AbilityStudio.Model`、`AbilityStudio.Editor`）。EC 的包以后改名或拿掉，只影响这个文件夹。
- `WeaponWorkshopWindow`：菜单 `MMF → 武器工坊`。左边列出 `Assets/_MMF/Data/Weapons/`（含子文件夹）里所有 `SkillDefinition`，按路径排序，项目里增删武器自动刷新；右边用 `InspectorElement` 嵌入 EC 工具自带的检查器（参数、"打开技能画板"、"保存技能"都是它的）；顶部"试玩预览"（`PlaygroundWindow.OpenSkill`）、"在 Project 里选中"。上次选中的武器按 GUID 记在 `EditorPrefs`。没有"恢复默认值"。
- 没改 EC 的包、`TuningWindow.cs`、`MMF.Editor.asmdef`；平底锅仍在数值窗口"武器"组。

**审查 / 实测**
- 编译 0 错误 0 警告；93 个测试全部通过（这次不碰场景）。
- 打开窗口：列表只有 `Tongs`（不列 `_Sandbox` 的钩爪、不列平底锅），自动选中，右边 14 个数值框；按钮有试玩预览 / 在 Project 里选中 / 打开技能画板 / 保存技能等。把冷却改成 2.5 → 资产里的值跟着变。复制一份武器 → 列表多一项；删掉 → 少一项。
- 这里改了数值原本**不会自动存盘**（EC 工具的做法，要点"保存技能"）；T013b 改成自动保存。测试时复制资产让 Unity 把改过的冷却存进了 `Tongs.asset`，已用 git 还原成 EC 的原版。

---

## 2026-11-17 · T012b · 出车后镜头固定在场地中间（可开关，试验）

> 用户的试验，**GDD 暂时不写**，以任务说明书为准。

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `CameraTuning`：加开关"车外镜头固定"（默认开）；车外镜头大小默认值 7 → 9；`CameraTuning.asset` 里也改成 9、开关开。
- `FollowCamera`：车外时开关开 → 镜头位置 = 场地中心（照旧经过 `ApplyBounds`，不露出地图外）；开关关 → 原来的延迟跟随。进出车的拉近拉远、平滑滑动照旧。
- Claude 小改动：`CameraTuning.cs` 在工作区是 CRLF（仓库里是 LF），统一成 LF。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 176 个、空 0 个；93 个测试全部通过。
- Play：车里镜头 5、在车上；出车后镜头 9、位置 (0,0)，玩家走到 (10,6) 或 (-12,-5) 镜头都不动，一屏看到整个 32 × 18 场地；回车拉近。把开关关掉（并把车外大小改成 7）后镜头跟着玩家走、在地图边停住；改回来正常。Console 没有报错。

---

## 2026-11-17 · T012a · 场地缩小到 32 × 18，场地大小放进数值窗口（试验）

> 用户的试验：出车后镜头固定、场地一屏放下。**GDD 暂时不写**，以任务说明书为准。

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新数值文件 `Data/MapTuning`（数值窗口"场地"组）：场地宽 32、场地高 18（🟡）。`MapTuning.asset` 由生成器在缺失时创建，已有的不覆盖。
- `MapBounds`：去掉组件上的 `_size`，改读 `MapTuning`；地面和四面墙每帧按它刷新，所以 Play 中改宽高马上生效。
- 生成器：填 `_tuning`；5 个怪物出生点改成 (0,7)、(-13,5)、(13,2)、(-10,-5)、(9,-5.5)；4 个蘑菇改成 (2,6)、(-11,-3)、(12,6)、(-13,7)。这些位置不跟着数值窗口的场地大小变。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 176 个、空 0 个；93 个测试全部通过。
- Play：地面 32 × 18；左右墙在 ±16.5、上墙 9.5、下墙按背包栏抬高到 -7.1；怪物从新出生点出来正常追人；Play 中把宽改成 24，地面和墙马上跟着变，改回 32 正常。Console 没有报错。
- 车外镜头还是跟着玩家（T012b 改成固定）。

---

## 2026-11-17 · T011b · 怪物扑完车以后在车附近走动 8～12 秒，再回车边

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `MonsterDefinition` 加：走动最少几秒 8、走动最多几秒 12、走动离车最近几格 3、走动离车最远几格 6（🟡）。
- `MonsterTruckRoutine` 加 `Wandering` 状态：扑车出手时进入，扑的那一下做完才开始计时；在离车外墙 3～6 格、地图以内随机选点（最多试 32 次）；到了就换点；约 2 秒没靠近当前路径点也换点；时间到 → `Approaching`（回车边重新等）。对外 `IsWandering`、`WanderTarget`。追玩家 / 停用时清回 `Approaching`。
- `MonsterTargeting`：不追玩家且在走动时，目的地换成走动点（仍走 `NextWaypoint` 绕车）。
- `MonsterAttack`：走动时不贴车停下、不判断打车。
- 生成器：`MonsterTruckRoutine` 填 `_truck`、`_map`，`MonsterTargeting` 填 `_truckRoutine`。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 175 个、空 0 个；93 个测试全部通过。
- Play（4 倍速，玩家待在车里约 6 分钟游戏时间）：怪物按"等 → 扑 → 走动 → 回车边等"循环；走动点都在离车 3～6 格；车血 100 → 36。Console 没有报错。

**遗留 / 观察**
- 走动点是在车四周随机选的，常常选到车的另一边，怪物就贴着车绕过去，所以走动时大部分时间离车只有 0.5～1.5 格，看起来像"绕车走"而不是"在旁边溜达"。符合任务说明，是否要改成"优先选自己这一侧附近的点"等用户试玩后决定。
- 原来就有的"怪多了挤在车尾角落"仍然偶尔出现。

---

## 2026-11-17 · T011a · 怪物在车边先等 8～12 秒，再扑车一下

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `MonsterDefinition` 加：车边最少等几秒 8、车边最多等几秒 12（🟡）。
- 新脚本 `Combat/MonsterTruckRoutine`：状态 `Approaching / Waiting / Ready`。第一次进入打车范围时随机一个等待时间开始倒数；被推出范围时不倒数也不清零；倒数完 → `Ready`；扑车出手时（`OnTruckAttackLaunched`）重新随机、从头再等；开始追玩家或怪物停用时清回 `Approaching`。
- `MonsterAttack`：每个物理帧先推进 `MonsterTruckRoutine`；在打车范围里但还没 `Ready` 时贴着车不动；扑车出手时通知它。**行为变化**：怪物正在蹲着准备扑车时如果开始追玩家，这一下直接取消（以前是打完、冷却后才追），符合 GDD §5.8.4"不管在哪一步都优先追玩家"。
- 生成器给每只怪物加 `MonsterTruckRoutine`、填引用。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 160 个、空 0 个；93 个测试全部通过。
- Play（玩家待在车里 55 秒）：每只怪到车边后倒数 8～12 秒、扑一下、再倒数；扑的时间错开。车血 55 秒里只掉了 15 滴（以前约 40 秒打光 100 滴）。Console 没有报错。

**遗留**
- 这一局 5 只怪都去了车尾，有一只卡在车尾左下角（被别的怪挡住，挤不到墙边），一直没开始等。这是原来就有的"怪多了挤在一起"（GDD 写着先不管），不是这次改出来的；T011b 加了走动以后再看。

---

## 2026-11-17 · T009f · 餐车血 0 = 失败画面，按 R 整局重开

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `TruckHealth` 加 `Destroyed` 事件（血从 >0 变成 0 时发一次）。
- 新脚本 `UI/GameOverScreen`（挂在背包栏那个 Canvas 上）：`Destroyed` 时 `Time.timeScale = 0`、关掉 `PlayerInputReader`、显示失败画面，并启用一份**单独复制出来**的 `Restart` 动作（所以没失败时 R 没效果）；按 R → `LoadSceneAsync` 重新载入当前场景。物体销毁时如果失败过就把 `timeScale` 改回 1。
- `MMFControls.inputactions`：`Gameplay` 里加 `Restart`（`<Keyboard>/r`）。
- `PlayerInputReader`：关掉输入时（失败时）不再因为"右键被取消"把东西扔出去。
- 生成器：失败画面 UI（全屏 72% 黑底 + "失败" 72 号字 + "按 R 重新开始" 32 号字，默认隐藏）；`requiredActions` 加 `Restart`；**生成后把 `Prototype.unity` 加进 Build Settings**（`ProjectSettings/EditorBuildSettings.asset` 改了，任务清单里列了；之前是空的，不加就没法重新载入场景）。
- 说明：`MMFControls.inputactions` 在工作区是 CRLF，这是 `* text=auto` + `core.autocrlf=true` 的正常检出，仓库里存的是 LF，不算改动。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 150 个、空 0 个；Build Settings 里 1 个场景；93 个测试全部通过。
- Play：车血打到 0 → `timeScale` 0、失败画面出现、玩家输入关闭；隔 1 秒怪物位置完全不变。调用重开 → 车 100（几秒后被打到 97）、玩家 5 格血、背包只有平底锅、`timeScale` 1、怪物回到各自出生点附近重新走。连续失败 / 重开两次都正常。Console 没有报错和警告。
- 因为 Unity 不在前台时模拟不了按键，"按 R"这一下是直接调用重开方法测的；真实按 R 需要用户试玩确认。

**怎么试玩**
- 待在车里等怪物把车打到 0（约 40 秒）：画面停住，中间显示"失败 / 按 R 重新开始"；按 R 回到开局。

---

## 2026-11-17 · T009e2 · 顶部中间的餐车血条

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新脚本 `UI/TruckHealthBar`：顶部中间深色底 + 绿色填充（用右侧锚点按 `Current / Max` 缩短）+ 白字 "Current/Max"。`Start` 时先显示一次，之后只在 `TruckHealth.Changed` 时刷新。尺寸 240×28、离顶部 46、颜色、字号是组件上的外观字段。
- 生成器：在背包栏那个 Canvas 里建 "Truck Health Bar"（锚在顶部中间），填引用。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 146 个、空 0 个；93 个测试全部通过。
- Play：填充长度和文字一致（98/100 → 0.98，59/100 → 0.59，0/100 → 空）；4:3 和 16:9 截图都在顶部正中间，不挡左上角血量方块。Console 没有报错。

**怎么试玩**
- 顶部中间看车血；待在车里让怪物打车，血条变短。

---

## 2026-11-17 · T009e1 · 餐车 100 滴血，怪物在车头 / 车尾打车

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新数值文件 `TruckTuning`（数值窗口"餐车"组）：餐车最多几滴血 100 🟡（下次 Play 生效）。生成器只在缺失时创建 `TruckTuning.asset`。
- `MonsterDefinition` 加"打车每下伤害"1 🟡。
- 新脚本 `Truck/TruckHealth`（挂在 `Truck` 上）：`Current` / `Max` / `CanBeHit` / `TakeHit` / `Changed(current, max)`。"到 0"的事件留到 T009f 要用时再加。
- `MonsterTargeting` 加只读 `IsChasingPlayer`、`TargetsFront`。
- `MonsterAttack`：打车和打玩家共用同一套蹲 / 扑 / 冷却；不追玩家时，怪物中心在自己那一头外墙外、高度在车身范围内、边到外墙 ≤ 攻击范围才蹲；水平朝车扑。删掉了 T009a 里自己那份重复的"在不在追"判断，改用 `MonsterTargeting.IsChasingPlayer`。
- 打完车的冷却期间如果玩家出车走近，怪物等冷却结束才去追（"这一下打完"）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 143 个、空 0 个；93 个测试全部通过。
- Play（玩家待在车里）：怪物到车尾 (-6.5, y) / 车头 (6.5, y) 就打车；走在车门上下（y = ±4 以上）的不打。5 只都到位后约每 2 秒共掉 5 滴，100 滴大约 40 秒打完（数值以后调）。
- 玩家出车站在车头旁：怪物改追玩家、打玩家（5 → 1）。车血 0 以后没有怪物再蹲。Console 没有报错。

**怎么试玩**
- 待在车里：怪物到车头车尾后闪一闪、扑向车。车血条是下一个 T009e2。

---

## 2026-11-17 · T009d2 · 倒地的样子：变灰、压扁、倒计时

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新脚本 `PlayerDownedView`：`Downed` 时方块变灰（只改 RGB，不碰透明度，所以和无敌闪烁不冲突）、显示缩放变成宽 1.2 倍 / 高 0.5 倍、隐藏头顶选中物品图标、头顶显示倒计时；`Revived` 时全部恢复。倒计时用协程，只在数字变化时改文字。颜色、比例、字号、位置都是组件上的外观字段。
- `PlayerDowned` 加只读属性 `RemainingSeconds`。
- 生成器：
  - **玩家结构变了**：方块图从 `Player` 本体挪到子物体 `Player Visual`，这样压扁时不会连带压扁头顶图标、扔东西的箭头和倒计时文字。`Player` 本体缩放还是 1，碰撞体大小不变。Claude 查过没有别的代码读玩家本体上的 `SpriteRenderer`；`PlayerHitReaction` 的闪烁改成指向 `Player Visual`。
  - 新加 `Revive Countdown`（世界空间 `TextMesh`，内置字体，白字）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 137 个、空 0 个；93 个测试全部通过。
- Play：倒地时颜色 (0.55, 0.55, 0.55)、缩放 (1.2, 0.5)、头顶图标隐藏、碰撞体还是 1×1；剩 2.66 秒时显示"3"；复活后颜色 (1, 0.69, 0.24)、缩放 1、图标恢复、倒计时消失。临时把倒地时间改成 8 秒截图确认样子（测完改回 3，数值文件没改）。Console 没有报错。

**怎么试玩**
- 出车让怪物把你打到 0：方块变灰躺平，头上 3、2、1，然后在车中间复活。

---

## 2026-11-17 · T009d1 · 血归零倒地 3 秒，在车正中间复活（规则）

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `PlayerHealthTuning` 加：倒地几秒 3（🟡）。
- `PlayerHealth`：`IsDown`（血 = 0）、`Downed` / `Revived` 事件、`Revive()`（按当时的最多几格血回满、发 `Changed`、开始无敌）。致命一击不开始无敌（倒地期间不闪）。
- 新脚本 `PlayerDowned`：倒地时取消蓄力、关掉输入（`PlayerInputReader`）、取消煎、停住移动、**暂停背包自动捡东西**（Codex 加的，见遗留）、放下锅台；时间到（且致命一击的弹开已结束）移到车正中间、调 `Revive()`、恢复。
- `PlayerInteractor`：`Lift()` 记下举起前的位置；新 `DropCarriedStation()`：先试倒地位置那一格，放不下回到举起前的位置。
- `MonsterTargeting`：玩家倒地时和在车里一样，不追，去车头车尾。
- `PlayerHitReaction`：致命一击的弹开期间也能穿怪，避免倒在怪物中间被卡住。
- 生成器挂 `PlayerDowned`、填引用（怪物的 `MonsterTargeting` 多了 `_playerHealth`）。
- **Claude 小改**：Codex 把 `MonsterTargeting.cs` 存成了 CRLF，Claude 改回 LF。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 132 个、空 0 个；93 个测试全部通过。
- Play：
  | 情况 | 结果 |
  |---|---|
  | 车外被打到 0 | 倒地，输入关闭；1.5 秒后没有怪物在追 |
  | 3 秒后 | 在 (0, 0) 车中间，血 5/5，开始无敌（之后结束、恢复碰撞），输入恢复，背包和之前一样（平底锅 ×1） |
  | 蓄力时被打到 0 | 蓄力取消，平底锅还在背包里，没有扔出去 |
  | 车外举着锅台被打到 0 | 锅台回到举起前的 (-5, 2.5)，碰撞体恢复 |
- Console 没有报错和警告。

**遗留**
- 倒地时**不会自动捡东西**：Codex 自己加的（停用了 `PlayerBackpack`），任务里没写，已告诉用户，用户确认保留（2026-11-17），已写进 GDD。
- "锅台放在倒地的那一格"实际上用不到：车外放不下；车里那一格被玩家自己占着也放不下，所以总是回原位。怪物进不了车，车里不会倒地，暂时没影响。

---

## 2026-11-17 · T009c · 被打弹开 + 1 秒无敌（一闪一闪、能穿怪）

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `PlayerHealthTuning` 加：被打弹开多远 0.5、被打后无敌几秒 1（🟡）。
- `PlayerHealth`：按游戏时间记无敌；`CanBeHit` = 有血且不在无敌；掉血后自动开始无敌，发 `Hit(direction)` 事件；公开 `StartInvincibility()`（T009d 复活要用）和 `InvincibilityStarted` 事件。
- 新脚本 `PlayerHitReaction`：
  - 弹开：0.1 秒内沿"怪物指向玩家"的方向走完弹开距离，每个物理帧先做形状扫描，被墙挡住就停；弹开期间让 `PlayerMovement` 让出控制。
  - 闪烁：无敌期间透明度在原值和 0.3 倍之间切换（外观字段）。
  - 穿怪：用 `Physics2D.IgnoreCollision` 关掉玩家和每只活着的怪物之间的碰撞；无敌结束时如果还和怪物重叠，继续穿，直到不重叠才恢复。
- `Monster.cs`：加一个活着的怪物碰撞体集合（给穿怪用）；移动 / 避让 / `LimitDynamicContact` 的查询都跳过被忽略的碰撞对，所以穿怪时怪物不会贴着玩家停下。
- `PlayerShove`：穿怪时不推怪、不减速。`PlayerMovement`：加 `SetHitReactionControl`。生成器挂组件、填引用。
- **Claude 小改**：Codex 把 `PlayerShove.cs` 存成了 CRLF，Claude 改回 LF。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 125 个、空 0 个；93 个测试全部通过。
- Play：
  | 情况 | 结果 |
  |---|---|
  | 被扑中 | 沿方向 (0.48, 0.88) 弹开 0.50 格；之后无敌、能穿怪、透明度 0.3 / 1 闪 |
  | 连续被打 | 间隔 1.5～2 秒（无敌 1 秒内不掉血） |
  | 无敌时朝一只怪走 | 从 x=12 走过 x=15 的怪物到 x=26.5，怪物位置不变 |
  | 无敌结束时站在怪物里 | 无敌结束（可以再被打），但仍能穿怪；走出来后恢复互相挡住，被忽略的碰撞对 = 0 |
  | 背对地图上边墙被打 | 停在 y=14.49（墙在 15，玩家半宽 0.5），不穿墙 |
  | 怪物在穿怪时死掉 | Unity 停用碰撞体时会自动清掉忽略状态，重生后不会一直能穿 |
- Console 没有报错和警告。

**怎么试玩**
- 出车让怪物扑中你：弹开一点、一闪一闪 1 秒，这时能直接走穿怪物。闪完再碰到怪物又会被挡住、能挤开。

---

## 2026-11-17 · T009b · 左上角显示玩家血量

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新脚本 `UI/PlayerHealthBar`：左上角一排方块，数量 = `PlayerHealth.Max`，有血红色、掉了深灰半透明。只在 `PlayerHealth.Changed` 时刷新，没有 `Update`；方块只在数量不够时新建。大小 18、间距 5、边距 20、两种颜色是组件上的外观字段。
- 生成器：在背包栏同一个 Canvas 里建 "Player Health Row"（锚在左上角），填 `PlayerHealth` 引用。
- Codex 那边没有权限操作 Unity，场景生成、测试、试玩都由 Claude 做。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 118 个、空 0 个；93 个测试全部通过。
- Play：开局 5 红；扣 2 下 → 红红红暗暗；扣到 0 → 全暗。截图看 16:9、4:3 都贴在左上角，不挡背包栏。Console 没有报错。

**怎么试玩**
- Play，左上角 5 个红方块；出车让怪物扑中你，每下少一个。

---

## 2026-11-17 · T009a · 怪物"蹲一下再扑"打玩家 + 玩家血量

**做了什么**（Codex 编写，Claude 审查，一次通过）
- 新数值文件 `PlayerHealthTuning`（数值窗口"玩家血量"组）：最多几格血 5 🟡。生成器只在缺失时创建 `Data/Tuning/PlayerHealthTuning.asset`。
- `MonsterDefinition` 加 4 个攻击数值：攻击范围（边到边）1、攻击前提示 0.5 秒、攻击冷却 1.5 秒、每下伤害 1（都是 🟡）。
- 新脚本 `PlayerHealth`：`Current` / `Max` / `CanBeHit` / `TakeHit` / `Changed` 事件。血到 0 只是停在 0（倒地是 T009d）。`TakeHit` 的方向参数留给 T009c 的弹开用。
- 新脚本 `MonsterAttack`：只在追玩家时，边到边 ≤ 范围就进入"蹲"（停下、在橙色和原色之间闪），蹲完朝玩家扑一段（距离 = 攻击范围，被碰撞挡住就停），扑出那一刻玩家还在范围里、不在车里、血 > 0 才扣血；冷却从扑出时算。蹲的时候被打中照常闪白，闪白优先，闪完再继续提示色。
- `Monster.cs`：只在 `FixedUpdate` 里接入 `MonsterAttack.Step`（蹲时不走、扑的位移走原来的碰撞裁切；被挤 / 被打后退优先），加了一个 `IsHitFlashing`。
- 生成器：玩家加 `PlayerHealth`，5 只怪物加 `MonsterAttack` 并填引用。
- **Claude 小改**：Codex 把 `Monster.cs` 存成了 CRLF，Claude 改回 LF（BOM 不变）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用 117 个、空 0 个（比之前多 21 个 = 5 只怪 × 4 + 玩家 1）；93 个测试全部通过。
- Play（把玩家按住在一只怪物旁边）：掉血时间 61.00 / 63.02 / 65.06 / 67.08 / 69.10，每次约 2 秒（蹲 0.5 + 冷却 1.5），到 0 以后不再掉、不再蹲。
- 蹲的时候把玩家挪走：0.5 秒后扑出，扑空，血不变，进入冷却。
- 玩家在车里 8 秒：没有怪物蹲，血不变。
- 蹲的时候打死怪物：怪物消失、不再扑（重生时 `OnEnable` 全部重置）。
- Console 没有报错和警告。

**怎么试玩**
- Play，出车站着不动：怪物靠过来停下、橙色一闪一闪、扑过来。血量现在还看不到（T009b 做左上角方块）。
- 怪物闪的时候走开：扑空。

**遗留**
- `MonsterAttack` 自己也按 `ShouldChase` 记了一份"在不在追"，和 `MonsterTargeting` 用同样的输入、同一个物理帧里算，结果一致；以后如果要改追人规则，两处都会跟着 `ShouldChase` 走。

---

## 2026-11-17 · T008c · 扔出去的东西撞到怪物会被挡住、弹一点点

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `ThrowTuning`：新增"撞怪物后保留多少速度（0～1）"，默认 0.2 🟡。撞墙还是 0.5。
- `ThrownItem`：
  - 扔出时用 `FindObjectsByType<Monster>(Include)` 一次性缓存所有怪物的碰撞体（怪物死了是停用、重生是重新激活，所以停用的也要算进来）。
  - 每次检测都读怪物当时的包围盒；停用的怪物跳过。
  - 墙和怪物用同一套 `Separate` / `Sweep` / 反射代码，只是反弹系数按障碍物种类选。
  - 不会调用怪物的任何方法，怪物没反应。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用都不为空；93 个测试全部通过。
- Play（冻住一只怪物放在 (6, 8)，用户调的出手速度 8）：

  | 情况 | 结果 |
  |---|---|
  | 正对着扔 | 停在 x=5.35（理论值：接触点 5.4，撞上时速度 5.51 × 0.2 后弹回 0.05） |
  | 斜着擦到 | 被怪物左面挡住，弹回 |
  | 怪物停用后 | 穿过，停在 6.67 |

  怪物的血量和位置都没变。Console 没有报错。

---

## 2026-11-17 · T008b2 · 扔出去先贴地匀速平移一段，再越滑越慢

**做了什么**（Codex 编写，Claude 审查；补充 1 轮，因为用户改了设计）
- 第一版：空中飞一段，有影子，东西升高再落下（新脚本 `ThrownItemVisual`）。用户试玩后觉得怪，改成**贴地匀速平移**，不升高、没有影子。GDD 已改。
- 补充 1：删掉 `ThrownItemVisual`（连同 `.meta`），`ThrownItem` 的显示改回自己的 `SpriteRenderer`。
- 最后的结果：
  - `ThrowTuning`：新增 `_minimumAirTime`、`_maximumAirTime`，中文名是"没蓄力时匀速平移几秒"（默认 0）和"蓄满时匀速平移几秒"（默认 0.5 🟡）。字段名里保留了 "Air"，这样以后改中文名不会丢掉已存的值。
  - `PlayerThrow.Release`：按蓄力进度算出平移时间，传下去。
  - `PlayerBackpack.DropItem` 的扔出重载：多了一个 `airTime` 参数，Q 的行为不变。
  - `ThrownItem`：先进入平移段（`_glideTime`，没有摩擦），再进入滑行段（有摩擦），两段共用 `Move` 处理撞墙反弹。平移段在一帧里没用完的时间会接着拿去滑行。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用都不为空；93 个测试全部通过。
- Play（用户把蓄满时的出手速度调成了 8）：

  | 情况 | 结果 |
  |---|---|
  | 蓄满 | 停在 6.67 格（理论值 8×0.5 + 8²/24） |
  | 没蓄力 | 1.04 格 |
  | 半蓄力（第一版测的） | 3.39 格 |
  | 车里朝右墙扔 | 4.96 格，弹回后还在车里 |
  | 车里朝门扔 | 从门出去 |
  | 撞地图上边 | 弹回 |
  | 斜着撞墙 | 斜着弹开 |

- 扔出去的东西没有子物体、只有一个渲染器（没有影子），大小 0.4。
- Console 里清掉旧的报错后再测，没有新的报错。旧报错来自第一版 `ThrownItemVisual.LateUpdate`，那个脚本已经删了。

---

## 2026-11-16 · T008b1 · 用力扔出去：地上滑、摩擦减速、撞墙反弹

**设计改动**：用户把"丢到指定位置"改成"用力扔、有惯性"，GDD 已经改了。原来写好、还没提交的"飞到指定距离"版 T008b 撤掉了（代码和任务说明都删了）。重新拆成 T008b1（滑 + 反弹）和 T008b2（空中一段）。

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `ThrowTuning`：删掉"丢多远"的两个字段，新加 4 个（🟡 暂定）：没蓄力时的出手速度 5、蓄满时的出手速度 12、地面摩擦 12、撞墙后保留多少速度 0.5。
- `PlayerThrow`：`Distance` 换成 `Charge`（0～1）和 `LaunchSpeed`。`Release` 从选中格拿出 1 个，按"方向 × 速度"扔出去；选中格是空的就什么都不扔。新增序列化字段 `_walls`（会挡住扔出物的墙），由生成器填入：6 面餐车墙 + 4 面地图墙，不包括车门上挡怪物的隐形墙。
- `ThrowArrow`：箭头长度按 `Charge` 在 1 到 3 之间变化。这两个长度是外观字段，不进数值文件。
- `ThrownItem`（新）：
  - 匀减速滑行。只和上面那些墙的包围盒（按物品半个大小扩大）求射线交点和法线，所以怪物、锅台、玩家都不会挡住它。
  - 撞墙按反射方向弹回，速度乘以保留比例；一帧里可以处理多次碰撞，不会穿墙。
  - 停下以后调用 `PlayerBackpack.DropItem`，变成普通 `WorldItem`，计时从这时开始。
- `PlayerBackpack.DropItem`：加了一个带落点和可选扔出参数的重载，Q 的行为不变。
- **Claude 小改**：`ThrowArrow.cs` 原来的工作区副本是 CRLF，改回 LF，和项目统一。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，引用都不为空（扔出物的墙 10 面，没有空的）；93 个测试全部通过。
- Play，直接调用组件的方法测：

  | 情况 | 结果 |
  |---|---|
  | 蓄满朝空地扔 | 停在 6.00 格（理论值 6） |
  | 没蓄力 | 1.04 格（理论值 25/24） |
  | 朝地图上边直扔 | 弹回来，停在 y=14.00（理论值 14.0） |
  | 斜着扔向墙 | 横向继续走，纵向弹回 |
  | 车里朝右墙扔 | 弹回，停在 x=5.12，还在车里（理论值 5.12） |
  | 车里朝上门扔 | 从门出去，停在 y=6 |
  | 车里斜着扔 | 留在车里 |
  | 蓄力时换到空格再松手 | 什么都不扔 |

- 停下 2 秒后可以捡（`canPick=True`）。Console 没有报错。
- `ThrowTuning.asset` 里旧的"丢多远"字段（用户调的 3.5）已经作废，新字段用代码默认值。这个资源文件和用户调的 `PlayerTuning.asset`（最大速度 10）都没提交。

---

## 2026-11-16 · T008a · 右键蓄力 + 箭头（先不丢）

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `ThrowTuning`（新，数值窗口"丢东西"组）：蓄满要几秒 1、没蓄力时丢多远 1、蓄满时丢多远 6（🟡 暂定）。
- `PlayerThrow`（新）：管蓄力规则，有 `TryStartCharge` / `Release` / `Cancel` / `SetAim`，并提供 `Distance`、`Direction`。
  - 不能蓄力：选中格是空的，或者 `PlayerInteractor.CanDrop` 为 false（举着锅台、正在煎）。
  - 这一步的 `Release` 只结束蓄力，不丢东西。
- `ThrowArrow`（新，玩家的子物体）：用网格画一条线加一个箭头尖，半透明白色。只在长度或外观变了时更新网格，不分配新数组。
- `MMFControls.inputactions`：新增 `Throw` 动作，绑定鼠标右键。
- `PlayerInputReader`：
  - 右键按下开始蓄力，松开调用 `Release`。
  - 蓄力时每帧把鼠标的世界坐标传进去。
  - 左键回调最前面加了一步：正在蓄力就只取消蓄力，然后 return。
  - 计算鼠标世界坐标的代码抽成了 `TryGetMouseWorldPosition`，和攻击共用。
- 生成器：给玩家加 `PlayerThrow` 和箭头子物体，加载 / 创建 `ThrowTuning.asset`（已经存在就不覆盖）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，96 个引用都不为空，`ThrowTuning.asset` 只有一个；改值后重新生成，值不被覆盖；93 个测试全部通过。
- Play，直接调用组件的方法测：
  - 每 0.2 秒记录一次距离：1.22 → 2 → 3 → 4 → 5 → 6，1 秒后一直是 6。箭头网格长度 6，箭头朝向跟着鼠标方向。
  - 松开以后箭头消失，背包里的东西没变。
  - 空格子、举着锅台时，蓄力开始不了。
- 模拟鼠标测不了：Unity 窗口不在最前面时，输入设置（`ResetAndDisableNonBackgroundDevices`）会停掉鼠标，模拟的点击到不了游戏。右键接线和"左键先取消"是看代码确认的，要用户手动试玩确认。
- Console 没有报错。

---

## 2026-11-16 · T007 · 进了餐车镜头固定在车中间

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `MapBounds`：新增只读属性 `BackpackScreenFraction`，值是 `RefreshLayout` 里已经算出的背包栏占画面高度的比例。原来的行为不变。
- `FollowCamera`：
  - 车里：镜头固定在 餐车中心 − 镜头半高 × 背包栏比例。这样车在背包栏上方那块画面的正中间。
  - 车外：照常跟随。
  - 进出车：位置从当前位置平滑过渡，用 `ZoomDuration` + `SmoothStep`，和拉近拉远同时进行。出车时跟随目标单独继续算，所以滑向移动中的玩家也很平顺。
  - 开局在车里：直接在固定位置。
- 没有新的数值，过渡时间就是"拉近拉远时间"。
- `Prototype.unity`：重新生成。生成前用户在 Unity 的对话框里点了"保存"，生成后场景内容由生成器决定。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，90 个引用都不为空；93 个测试全部通过。
- Play：开局镜头在 (0, −0.603)，等于 0 − 5 × 0.1205，和算的一样。在车里把玩家移到 (−4, 2)、(4, −2)，镜头一点没动。
- 逐帧记录镜头位置（约 1.9 万帧）：出车、进车都平滑，每帧最大移动 0.063，没有跳动。
- 出车 0.2 秒后进车、再 0.15 秒后又出车：每帧最大移动 0.029，没有跳动，最后停在玩家身上，镜头大小 7。
- Console 没有报错。唯一一条警告是 T006d1 审查时临时测试字段留下的旧消息，那个字段已经删了。

---

## 2026-11-16 · T006d2 · 怪物、武器、掉落表放进数值窗口

**做了什么**（Codex 编写，Claude 审查，补充 1 轮）
- `MonsterDefinition`、`WeaponDefinition`、`DropTable` 加了分组（怪物 5、武器 6、掉落 7）和中文名。只在出生时读的值标了"（下次出生生效）"：大小、血量、颜色、去车左边的几率。
- 补充 1（`TuningWindow`）：列表和嵌套字段里也显示中文名（掉落表每行的"掉落物""几率"）。
  - 列表改用 `ReorderableList` 自己画，加行、删行、拖动排序、几率滑条都保留。
  - 窗口缓存每个资源的 `SerializedObject`，关窗口时释放。
- **Claude 小改**：`TuningWindow.DrawField` 加了一个可选参数 `label`，列表每行的标题传入"元素 N"。原来变成了英文 "Element N"。
- `CursedDumpling.asset`、`FryingPan.asset`：Unity 保存时补写了之前文件里没有的字段，值全是原来的默认值。

**审查 / 实测**
- 编译 0 错误 0 警告；93 个测试全部通过。
- 截图：7 组按顺序显示，名字都是中文；掉落表每行显示"元素 0 / 掉落物 / 几率"，几率是 0～1 滑条。
- Play 中把武器伤害改成 3：一下打死 3 血的怪物。
- Play 中怪物移动速度设成 1.5：实测每秒走 1.44。代码每个物理步都读速度，所以改了马上生效。测完伤害、速度都已恢复默认值。

---

## 2026-11-16 · T006d1 · 数值窗口 `MMF → 数值`

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `TuningAttributes`（新）：
  - `TuningGroup(组名, 顺序)` 标在数值文件的类上，这个类就会出现在窗口里。
  - `TuningLabel(中文名)` 标在字段上；没标的字段也会显示（用默认名），所以新加的数值一定会出现。
- `TuningWindow`（新，编辑器）：菜单 `MMF/数值`。
  - 用 `TypeCache` 自动找到所有标了的类和它们的资源，按组列出来，每组可以折叠。
  - 改了就 `ApplyModifiedProperties` + 保存资源，支持撤销。
  - 每个资源有"恢复默认值"（先确认）：只恢复数字、布尔、向量、颜色这类简单字段，物体引用和列表不动。
  - 有新资源时窗口自动刷新。
- 4 个数值文件加了分组和中文名：玩家、背包、煎锅、镜头。"下次 Play 生效""下次开始煎时生效"写在中文名里。
- **Claude 小改**：`TuningWindow.OnGUI` 开头加了一行 `EditorGUIUtility.labelWidth = Mathf.Max(220f, position.width * 0.55f)`。原来中文名太长会被截断。

**审查 / 实测**
- 编译 0 错误 0 警告；93 个测试全部通过。
- 截图：4 组按顺序显示，名字都是中文，加宽以后不再截断。
- 临时给 `PlayerTuning` 加了一个字段：不改窗口代码就出现在窗口里。测完已删掉。
- 改成 6 → 文件马上存成 6；"恢复默认值" → 最大速度 5、车外镜头 7，文件也改回去了。
- Play 中把车外镜头改成 9：镜头马上变成 9；退出 Play 后文件里还是 9。测完已恢复默认值。

---

## 2026-11-16 · T006c · 整理：煎锅、镜头数值搬进数值文件

**做了什么**（Codex 编写，Claude 审查，一次通过；整理任务，行为不变）
- `CookingTuning`（新）：互动距离 1、一次放 1 个、每轮 4 个字母、每轮 10 秒（这两个在开始煎时读）、翻面动画 0.4 秒。
- `CameraTuning`（新）：车里镜头 5、车外 7、拉近拉远 0.5 秒、跟随延迟 0.2。
- `FryingStation`、`FryingPanel`、`FollowCamera`：数值字段改成从数值文件读。画面宽度（界面排版）留在 `FryingPanel` 上。
- 生成器：创建 / 复用 `Data/Tuning/CookingTuning.asset`、`CameraTuning.asset`，已经存在就不覆盖。测试里也给组件填了临时的数值文件。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，145 个引用都不为空；93 个测试全部通过；Console 没有报错。
- 改了跟随延迟再生成场景：值没被覆盖，两个资源各只有 1 个。测完改回原值。
- Play：
  - 镜头车里 5.00、车外 7.00；Play 中把车外改成 9，马上变成 9.00。测完改回 7。
  - 离锅台边缘 1 格时能互动；一次放 1 个；开始煎时每轮 10 秒。

---

## 2026-11-16 · T006b · 整理：背包、掉落物数值搬进数值文件

**做了什么**（Codex 编写，Claude 审查，一次通过；整理任务，行为不变）
- `BackpackTuning`（新）：格数 5、每格叠 3（这两个只在开局读，Tooltip 写了"下次 Play 生效"）、捡起距离 0.5、丢掉后 2 秒才能捡回、掉落物 60 秒消失、头上"x"显示 1 秒。
- `PlayerBackpack`：6 个数值字段改成从 `BackpackTuning` 读。外观字段（图标、掉落物大小）留在组件上。
- `MonsterDrops`：消失时间改读 `BackpackTuning`（和普通掉落物一样 60 秒）。散开半径 0.5 搬进 `DropTable`，每种怪物的掉落表各自一个。
- 生成器：创建 / 复用 `Data/Tuning/BackpackTuning.asset`，已经存在就不覆盖；删掉了旧的散开半径和消失时间设置。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，142 个引用都不为空；93 个测试全部通过；Console 没有报错。
- 改了捡起距离再生成场景：值没被覆盖，资源只有 1 个。测完改回原值。
- Play：
  - 5 格；4 个怪肉分成 3 + 1；"x" 显示 1.00 秒；Q 丢下的东西 2 秒后能捡、60 秒消失。
  - Play 中把"丢掉后几秒能捡回"改成 5：下一个丢的东西马上变成 5 秒。测完改回 2。
  - 怪物掉落 200 次：最远 0.499，60 秒消失。

---

## 2026-11-16 · T006a · 整理：玩家数值搬进数值文件

**做了什么**（Codex 编写，Claude 审查，一次通过；整理任务，行为不变）
- `PlayerTuning`（新 ScriptableObject）：最大速度 5、加速时间 0.1、减速时间 0.1、挤怪物速度比例 0.5，默认值和原来一样。
- `PlayerMovement`：删掉 3 个数值字段，改成每次用的时候从 `PlayerTuning` 读。`PlayerShove`：`_speedRatio` 也改成从 `PlayerTuning` 读；检测距离是技术数值，留在组件上。
- 生成器：创建 / 复用 `Data/Tuning/PlayerTuning.asset`，已经存在就不覆盖。
- `FryingSequenceTests`：测试里给 `PlayerMovement` 填了一个临时的 `PlayerTuning`。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，136 个引用都不为空；93 个测试全部通过；Console 没有报错。
- 把最大速度改成 7 再生成场景：值还是 7，资源只有 1 个（生成器没有覆盖）。测完改回 5。
- Play：
  - 正常速度 5。
  - Play 中把数值文件改成 8：马上变成 8，不用重开 Play。测完改回 5。
  - 挤怪物时速度 2.5，和原来一样。

---

## 2026-11-15 · T005d2 · 玩家能慢慢挤开怪物

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `PlayerShove`（新，放在 Player 上，`[DefaultExecutionOrder(-100)]`）：每个物理帧沿玩家的移动方向短距离 `Cast`。前面挡着怪物时，调用 `Monster.Shove(位移)`，并让 `PlayerMovement` 这一帧用 🟡 0.5 倍速度。比例和检测距离（0.05）都是序列化字段。
- `Monster.Shove`：把被推的位移排进本帧的移动里，走现有的碰撞检测，不扣血、不闪白，本帧不自己追；击退优先。
- `PlayerMovement`：新增 `SetSpeedMultiplier`，以及只读的 `MoveDirection`、`MaxSpeed`（`PlayerShove` 要用）。
- 生成器：给 Player 加 `PlayerShove`。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，134 个引用都不为空；93 个测试全部通过；Console 没有报错。
- Play：
  - 空地上往右推 1 只怪：玩家速度 2.5，怪一直在前面约 0.97 处，不重叠、不扣血。
  - 把怪往上推到车底墙：怪停在墙外 (4, −3.91)，玩家也停下，速度 0。
  - 3 只怪三面围住、玩家朝下面那只走：3 秒从 y −9 挤到 −11.78，挤出去了。
  - 不按键时仍然不被推（T005d1 不变）。
  - 回归：车底迎面相撞的两只能错开；自然跑 25 秒，5 只怪都到了自己那一头。
- 注意：审查时第一次生成场景失败，因为编辑器还在 Play 模式（不是代码问题），停掉以后重新生成就好了。

---

## 2026-11-15 · T005d1 · 修卡死：怪物不再推玩家

**问题**（用户试玩发现）：被怪物贴近以后，角色会被卡住，WASD 都动不了。Claude 复现：
- 1 只怪贴上来，玩家不按键也被推着走（3 秒推了 1.35）。
- 3 只怪三面围住，会把玩家顶到车底墙上；按"下"反而被往上推。
- 原因：Kinematic 的怪物只和障碍物留 0.002 的空隙，比物理接触的 contact offset（0.01）小，物理引擎就把 Dynamic 的玩家挤开了。

**做了什么**（Codex 编写，Claude 审查，修了 1 轮）
- `Monster` 新增 `LimitDynamicContact`：怪物每次移动前，都检查自己离 Dynamic 刚体（玩家）够不够远，要保留"双方 contact offset + 原空隙"的距离，不会再往玩家那边靠近。玩家已经贴进这段间隙时，只允许怪物往远离玩家的方向走。直走、滑动、击退、避让都经过这个检查。
- **补丁 1**：第一版里，玩家主动顶住怪物时还是会被慢慢往后推（每秒 0.4）。原因是"往哪边算远离"的判断方向算反了。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，131 个引用都不为空；93 个测试全部通过；Console 没有报错。
- Play：
  - 1 只怪贴着、玩家不按键 3 秒：不动。玩家往右顶住怪 3 秒：只移动了 0.014。
  - 3 只怪三面围住：玩家不动；按"下"、"右"顶住时也只移动了 0.014；按"上"能正常走开。
  - 回归：车底、车顶迎面相撞的两只都能错开并到达两头；自然跑 25 秒，5 只怪都到了自己那一头。

---

## 2026-11-15 · T005c · 怪物掉落表

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `DropTable`（新 ScriptableObject）：条目 = 物品 + 几率，每条各自独立掷。`Roll(random01, results)` 是纯逻辑，规则是"随机数 < 几率"才掉。
- `MonsterDrops`（新，放在每只怪物上）：在 `Awake` 里订阅 `Monster.Died`，`OnDestroy` 里退订。这样怪物死后被关掉、重生时，订阅都不会丢。死的时候按掉落表生成 `WorldItem`：没有捡回延迟，60 秒消失，大小 0.4，散开半径 0.5（Claude 暂定，还要问用户）。
- 新物品：怪物手臂（紫红，Claude 暂定的占位色）、怪物腿（橙棕，同样是暂定），能煎成"煎怪物手臂""煎怪物腿"（颜色 × 0.65）。
- `Data/Monsters/CursedDumplingDrops.asset`：怪肉 0.6、手臂 0.3、腿 0.3。
- 地图上的 4 个测试怪肉拿掉了，4 个蘑菇保留。
- 测试：新增 `DropTableTests` 6 个，现在一共 93 个。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，131 个引用都不为空；93 个测试全部通过；Console 没有报错。
- Play：
  - 模拟掉落 1000 次：怪肉 605、手臂 299、腿 281，和几率一致。
  - 真的打死一只：掉了 1 条腿，离死的位置 0.45。等 22 秒重生后再打死：又掉了 1 条腿（0.49）。`Died` 的订阅数一直是 2（重生器 + 掉落），没有重复。
  - 怪物手臂能自动捡起，放进锅台能开始煎，煎的结果是"煎怪物手臂"。

---

## 2026-11-15 · T005b3 · 挥锅时扇形闪 0.2 秒（占位）

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `WeaponDefinition`：新增 `_swingFlashDuration`（🟡 0.2 秒）。
- `PlayerAttack`：新增 `Swung` 事件（武器、瞄准方向）。只要真的挥了就触发，车里挥空也触发。
- `SwingFlash`（新）：放在 Player 的子物体 "Swing Flash" 上。
  - 用一个复用的 64 段扇形网格，半径和角度取自武器数据，只在数据变了的时候重建。
  - 半透明白色，sortingOrder 5，时间到了就隐藏。
- 生成器：给 Player 加 "Swing Flash" 子物体（MeshFilter + MeshRenderer，材质用 Sprites-Default）。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，128 个引用都不为空；87 个测试全部通过；Console 没有报错。
- Play（模拟鼠标）：
  - 车外朝上挥：扇形朝上，范围正好是 90°、半径 1.5；1 秒后已经隐藏。
  - 车里朝右挥：会闪。选中空格时不闪。
  - 临时把范围改成 3、角度改成 180：扇形变成半径 3 的半圆，截图确认了；测完已经改回原来的数值。
- 注意：扇形画在玩家上面，会盖住半个玩家（占位效果，以后换成正式特效）。

---

## 2026-11-15 · T005b2b · 左键接上平底锅攻击

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `PlayerInteractor.Lift()` 改成返回 `bool`：正在煎菜、举着锅台（放不下也算）、在锅台旁边时返回 true，其他情况返回 false。行为不变。
- `PlayerInputReader`：处理左键 "Lift"。`Lift()` 返回 false 时，读 `Mouse.current.position`，用主摄像机（`Awake` 里取一次）换成世界坐标，再调用 `PlayerAttack.TryAttack`。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，124 个引用都不为空；87 个测试全部通过；Console 没有报错。
- Play（用 Input System 模拟鼠标点击）：
  - 车外鼠标在右：右边的怪扣血。鼠标在左：挥了，但右边的怪不扣血。
  - 选中空格：没挥。
  - 锅台旁边：举起锅台，没挥。举着锅台：放下锅台，没挥。
  - 煎菜画面打开时：没挥，也没举锅台。

---

## 2026-11-15 · T005b2 · 平底锅攻击逻辑（还没接鼠标）

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `WeaponDefinition`（新）：范围 🟡 1.5、角度 🟡 90°、伤害 🟡 1、冷却 🟡 0.4 秒。
- `ItemDefinition`：新增 `_weapon` 引用（为空 = 不是武器）。
- `WeaponArc`（新，纯 C#）：判断一个点在不在扇形里（含边界，瞄准方向为 0 时永远不在）。
- `PlayerAttack`（新，放在 Player 上）：`TryAttack(瞄准坐标)`。
  - 选中的不是武器，或者冷却没好 → 返回 false。
  - 否则开始冷却。在车里就到此为止；不在车里，就对范围内每只怪，用它碰撞体上离玩家最近的点做扇形判断，在扇形里的每只扣一次伤害。
- 生成器：生成 `Data/Weapons/FryingPan.asset`，填进平底锅物品；给 Player 加 `PlayerAttack`。
- 测试：新增 `WeaponArcTests` 11 个，现在一共 87 个。
- Claude 小改：Codex 新加的几行用了 CRLF，而这两个文件原来都是 LF。已统一成 LF（`ItemDefinition.cs`、`PrototypeSceneBuilder.cs`），内容没变。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，124 个引用都不为空；87 个测试全部通过；Console 没有报错。
- Play（script eval）：
  - 玩家在车外 (0, −8) 朝右挥：前方两只怪 (1, −8)、(1.2, −9) 都扣 1 血、闪白；背后那只 (−1, −8) 不扣。
  - 马上再挥返回 false（冷却）；1 秒后再挥又能打。
  - 选中空格返回 false。
  - 在车里挥返回 true，但怪不扣血。

---

## 2026-11-15 · T005b1 · 平底锅物品：开局第 1 格，丢在地上不消失

**做了什么**（Codex 编写，Claude 审查，一次通过）
- `ItemDefinition`：新增 `_neverExpiresOnGround`（🟡 默认关）。
- `PlayerBackpack`：新增 `_startingItems`，在 `Awake` 里按顺序 `TryAdd`。`DropItem` 对"不会消失"的物品用无限寿命，2 秒捡回延迟不变。`WorldItem` 没改。
- 生成器：生成 / 校正 `Data/Items/FryingPan.asset`（灰色"平底锅"，没有煎的结果，不会消失），并设为玩家的开局物品。

**审查 / 实测**
- 编译通过；场景生成 3 次，122 个引用都不为空；76 个测试全部通过；Console 没有报错。
- Play：
  - 第 1 格显示"平底锅"，其他格子是空的。
  - Q 丢下平底锅和一块怪肉，把出生时间往前拨 100 秒：平底锅还在、能捡；怪肉消失。
  - 拿着平底锅在锅台旁按 E：头上显示"x"，锅里没东西，没开煎的画面。

---

## 2026-11-15 · T005a3 · 怪物之间简单避让

**做了什么**（Codex 编写，Claude 审查，修了 1 轮）
- `MonsterAvoidance`（新，纯 C#）：`SelectDirection` 先往自己的右手边让；右边不通再往左边让；如果往左会和对面那只的让开方向一样，就原地等。
- `Monster`：只改了移动部分。被另一只怪挡住时，横移最多 🟡 0.5 秒（`AvoidanceDuration`）。还加了一个只读属性 `AvoidanceDirection`。被墙、被玩家挡住时和原来一样。
- `MonsterTargeting.NextWaypoint`：起点在车外框的安全区里（贴着车墙）时，先把起点投影到安全区边上，再算要绕哪个车角。以前这种情况会直接返回终点。
- `MonsterDefinition`：新增 `_avoidanceDuration`。
- 测试：新增避让测试和安全区内起点的测试，现在一共 76 个。

**补丁 1**：第一版里，车底迎面相撞的两只还是卡死。原因有两个：
1. 贴墙时路线算错，怪物顶着墙走，所以没触发避让。
2. 两只都往同一边让，还是面对面。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，121 个引用都不为空；76 个测试全部通过；Console 没有报错。
- Play 实测：
  - 车底 (±4, −4.1) 迎面相撞、车顶 (±4, 4.1) 迎面相撞：两只都能错开，15 秒内分别到达车头 / 车尾。
  - 自然跑 25 秒：5 只怪全部到达自己抽到的那一头。

---

## 2026-11-15 · T005a2 · 怪物改目标：追玩家 / 去车头车尾

**做了什么**（Codex 编写，Claude 审查，修了 1 轮）
- `MonsterTargeting`（新脚本）：
  - 出生时抽签：🟡 70% 去车尾（左）。
  - 追 / 不追：🟡 8 单位以内开始追，超过 10 单位放弃；玩家在车里就不追。
  - 目标在车的另一边时，先走到车外框的一个角（选总路程短的路线），再去目标。路线计算是纯函数 `NextWaypoint`，有测试。
- `Monster`：目标改成从 `MonsterTargeting` 拿；被挡住时沿碰撞面滑。删掉了原来的 `_target` 字段。
- `MonsterDefinition`：新增 3 个参数：开始追的距离、放弃的距离、去左边的几率。
- `TruckArea`：新增 `EndPoint(front)`（车头 / 车尾外墙中点）和 `ExteriorRect`（车外框）。
- 测试：新增 25 个（追 / 不追判断 + 绕车路线），现在一共 52 个。

**补丁 1**：第一版只靠沿墙滑：要去车另一头的怪被车身挡住，停在了错的一头；有的卡在车角（只留了 0.002 的空隙）。改成先绕到车角再走过去，空隙加大到 0.1。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，121 个引用都不为空；52 个测试全部通过；Console 没有报错。
- Play 实测：
  - 第 2 次：5 只怪全部到达自己那一头。
  - 两次实测里，追玩家（玩家在右边 (13,0) 时，抽到车头的那只追过去）、玩家回车后怪回到车头 / 车尾，都正常。
- **已知问题**：第 1 次实测，两只怪在车底下走同一条路，迎面相撞，互相挡住卡死了，停在下门旁边。原因是"怪物之间互相挡住"——这条是 Claude 写 T005a 时自己加的，用户没有定过。已经问用户怎么处理。

---

## 2026-11-15 · T005a · 怪物"咒化团子"：朝餐车走、被打、死亡、重生

**做了什么**（Codex 编写，Claude 审查通过，一次过）
- `MonsterDefinition`（SO，`Data/Monsters/CursedDumpling.asset`）存这些 🟡 数值：大小 0.8、血量 3、速度 1.5、重生 20 秒、闪白 0.1 秒、击退 0.3、颜色紫色。
- `Monster`（`MMF.Combat`）：
  - 运动学刚体，用 `Cast` 直线朝餐车中心移动，碰到东西就贴着停下；
  - `TakeHit(damage, direction)`：扣血、闪白、按碰撞限制往后推；
  - 血量归零就隐藏，并触发 `Died` 事件。
- `MonsterSpawner`：5 个出生点、每个点 1 只怪；死后 20 秒在原点重生。负责让玩家忽略门洞挡板（`Physics2D.IgnoreCollision`，没改 ProjectSettings）。
- `TruckArea`：新增两个门洞挡板的布局（看不见的碰撞体，只挡怪物）。
- 场景生成器：生成怪物数据、出生点、怪物、门洞挡板，并接好引用。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，106 个引用都不为空；27 个测试全部通过；Console 没有报错。
- Play 实测：
  - 5 只怪物直线朝车走，贴着车墙停下；
  - 正对上门的那只停在门外 (0, 3.91)，进不去；
  - 玩家从门正中能出去；
  - 打一下：闪白，往后推 0.30；打 3 下就消失，大约 20 秒后在出生点出现，又朝车走。
  - 截图：门洞里没有多出看得见的墙。
- 没有新增测试：说明书里"建议加测试"，但没把测试文件列进"要改的文件"，Codex 按规则没动测试文件。这是 Claude 写说明书的疏漏，以后要加测试时会把测试文件列进清单。

**发现的设计问题**（已问用户）：正对门口的怪会堵住门。玩家在车里打不到它（车里能挥但打不到），所以出不去。

**怎么试玩**：菜单 `MMF → Build Prototype Scene` → Play，出车看 5 只紫色方块朝车走、贴在车边，看会不会挡住你。

---

## 2026-11-15 · T004e · 煎锅台放置预览（影子 + 放不下时的红"x"）

**做了什么**（Codex 编写，Claude 审查通过，一次过）
- `PlayerInteractor`：把"目标格在哪、能不能放"抽成 `TryGetPlacement()`，预览和左键放下都调用它，所以影子位置和实际放下的位置永远一致。检测改用复用的 List，每帧不分配内存。举着锅台时，在 `LateUpdate` 里更新影子：用锅台自己的 Sprite 和颜色，透明度 🟡 0.5，Inspector 里叫 `Placement Alpha`。放不下时，影子上叠红"x"。放下以后影子隐藏。
- 场景生成器：新增 `Placement Preview`（SortingGroup），下面有影子和红"x"两个子物体，并接好引用。

**审查 / 实测**
- 编译 0 错误 0 警告；场景生成 3 次，74 个引用都不为空；27 个测试全部通过；Console 没有报错。
- Play 实测：
  - 举起之前没有影子；举起以后，朝右时影子在右边一格，朝上时影子在上面一格。
  - 贴着右墙朝右时，影子上出现红"x"；这时点左键，锅台还举着，头顶不闪"x"。
  - 在空地上放下，锅台落在影子的位置 (1, -0.5)；放下后影子消失。
  - 截图确认影子是半透明的。

**怎么试玩**：在锅台旁点左键举起，四处走动和转向，看前方的影子；走到贴墙的地方看红"x"；在空地上点左键放下。

---

## 2026-11-15 · T004 · 煎锅台（E 放食物、WASD 煎、左键搬锅台）

**做了什么**（Codex 编写，Claude 审查通过，修了 2 轮）
- `FryingSequence`（纯 C#）：两轮、每轮 4 个随机 W/A/S/D（可重复）；按对推进，按错没惩罚；第 1 轮做完翻面；每轮 10 秒，超时就烧焦；可以取消。
- `FryingStation`：锅台 1×1、挡路，记录锅里的东西。🟡 可调：操作距离（按到锅台最近点算）、每次放几个、每轮字母数、每轮秒数。
- `FryingPanel`：屏幕右侧 1/3 宽的画面，下沿在背包栏上方，背景不透明。锅的 Sprite 可以换。显示食物、翻面动画、字母（按对变绿）、轮次和倒计时（中文）。
- `PlayerInteractor`：处理 E 键的各种情况（放入、替换、空手拿回、显示"x"）、E / Esc 退出、煎好或烧焦后放进背包，以及左键举起和放下锅台。
- `TruckArea`：新增车内格子（从内部左下角开始对齐）、"整个格子在车里"的判断（贴墙也算在车里）、左上角格子。
- `PlayerBackpack`：新增放入、取出、掉在脚下、头顶"x"（🟡 1 秒）。`PlayerMovement`：新增煎的时候锁住不动、记录最后移动方向（4 个方向）。`PlayerInputReader`：新增 E、Esc、左键、煎用的 WASD；煎的时候 1–5、滚轮、Q 无效；举着锅台时 Q 无效。
- 新物品：煎怪肉、煎蘑菇、焦土。`ItemDefinition` 新增"煎的结果"字段。占位图：`Art/Placeholder/Pan.png`、`Failure.png`。
- 测试：EditMode 共 27 个（原来 4 个 + 新增 23 个）。

**补丁 1**（Claude 实测发现）
- 玩家贴着锅台站时离锅台中心 1.01，按中心距离算是够不着 → 改成按到锅台最近点的距离算。
- 锅台放下时，目标格和玩家的边刚好接触，也被算成重叠，所以几乎放不下 → 检测框每边缩小 0.05。
- 格子是按世界整数坐标对齐的，锅台没法贴上墙 → 改成对齐车内，开局放在 (-5, 2.5)。
- 画面盖住了背包栏第 5 格；画面文字是英文 → 都改了。

**补丁 2**
- 7 个测试失败：测试里用 `SendMessage("Awake")`，EditMode 下不会执行 Awake → 改成第一次用到时再取组件。
- 画面背景透明度是 0.98，透出了地图上的测试物品（就是之前那个"小深色方块"）→ 改成 1。
- Claude 小改：删掉了 Codex 加在 `FryingPanel.Awake` 里、运行时强制把透明度设成 1 的代码（场景生成器已经设好，留着会盖掉以后在 Inspector 里调的颜色）。

**审查 / 实测（Claude 用 Unity CLI）**
- 编译 0 错误 0 警告；场景生成 3 次，71 个引用都不为空；27 个测试全部通过；Console 没有报错。
- Play 实测：
  - 从下面走到锅台旁按 E，能打开画面；
  - 按错不会推进；两轮后得到煎怪肉 / 煎蘑菇，放进背包；
  - 一轮超过 10 秒变焦土；
  - Esc 退出后生肉留在锅里，空手按 E 能拿回；
  - 拿着煎好的东西按 E，头顶出现"x"；
  - 举起锅台后放在前方格子，贴右墙也能放，车外放不下；
  - 截图确认画面不透明、不盖背包栏、文字是中文。
- 没法用 CLI 验证的：真的按键盘和鼠标的手感、翻面动画看起来怎么样。要你试玩。

**怎么试玩**
1. 菜单 `MMF → Build Prototype Scene` → Play → 点一下 Game 窗口。
2. 出车捡一块怪肉或蘑菇，回到车里左上角的锅台旁边，按 E。
3. 照右边的字母按 4 个 → 翻面 → 再按 4 个 → 煎好的东西进背包。
4. 试一下：等 10 秒不按（变焦土）、中途按 Esc（生的留在锅里，空手按 E 拿回）、拿着煎好的东西按 E（头顶出现 x）。
5. 站在锅台旁点左键举起，往一个方向走一下，再点左键放下；到车外试试放不下。

---

## 2026-11-15 · T003 清理补丁 · 删掉用不到的代码

**起因**：用户新定规则"用不到的代码要删掉"（已写进 `CLAUDE.md` 审查清单和 `AGENTS.md`）。

**做了什么**（Codex 编写，Claude 审查通过）
- `TruckArea`：删掉没人订阅的 `OccupancyChanged` 事件、没人读的 `IsPlayerInside`，以及只为它们服务的 `LateUpdate` 和 `_player` 引用。镜头本来就直接调用 `Contains()`。
- `PlayerInputReader`：删掉没人读的 `MoveInput` 属性。
- `PrototypeSceneBuilder`：不再给餐车设置 `_player`；重新生成了场景。
- Codex 检查了其他代码和空文件夹，没发现别的可删项。

**审查 / 实测**：编译 0 错误 0 警告；场景里 55 个引用都不为空，`_player` 已从场景移除。Play 时车内镜头尺寸 5，走出下门后变成 7，停在 y = -12.59（和 T003 一样）。Console 没有报错。

**模板资源**（用户同意后由 Claude 删除）：删掉 `Assets/Welcome/`（模板欢迎页及其脚本、asmdef）和 `Assets/Scenes/SampleScene.unity`，用 Unity 的 `AssetDatabase.DeleteAsset` 删除，`.meta` 一起删掉了。Build Settings 里原来只有 SampleScene，这条也删了，所以**现在 Build Settings 是空的**；以后要出包时再把 `Prototype.unity` 加进去。删除后编译 0 错误 0 警告。

---

## 2026-11-15 · T003 · 大地图 + 镜头跟随 + 占位餐车 + 进出餐车拉近拉远

**做了什么**（Codex 编写，Claude 审查通过，一次过）
- `MapBounds`：54×30 的地图、地面和四面边界墙。下边的墙按背包栏上沿的高度自动抬高（再加 0.15 可调余量），玩家不会走到背包栏下面。
- `TruckArea`：12×7 的占位餐车，有浅色地板、深色墙（厚 0.5），上下墙正中各有一个 2 单位宽的门洞。可以判断玩家在不在车里。
- `FollowCamera`：用 SmoothDamp 跟随玩家（0.2 秒）；车内正交尺寸 5、车外 7，用 0.5 秒平滑切换；每帧把镜头限制在地图内。
- Player 出生在餐车正中间；8 个测试物品散放在车外地图各处。
- 场景生成器更新，沿用 T002 补丁的做法（新建场景后再加载资源，保存后重开检查引用）。
- Claude 删掉了 T001 留下的 `PrototypeArena.cs`。它已经没人引用，属于极小的清理，所以没再派给 Codex。

**审查 / 实测（Claude 用 Unity CLI）**
- 编译 0 错误 0 警告；连续生成场景 3 次，引用都不为空，Console 干净。
- Play 实测（用脚本模拟方向输入）：
  - 开局在车里，镜头尺寸 5。
  - 往左走，停在车墙内侧 x = -4.99，穿不过墙。
  - 从下门走出，镜头变成 7。
  - 一直往下走，停在 y = -12.59，刚好在背包栏上方（有截图）。
  - 地图四个角都停住了，镜头始终没有露出地图外面。
  - 捡东西、Q 丢弃正常。
  - Console 没有报错。
- 没法精确验证的：镜头拉近、拉远的过渡是不是"平滑"（CLI 每次读数间隔约 0.5 秒，比过渡本身还长），以及跟随的手感。这些要你试玩确认。

**注意**
- 测试物品 60 秒后会消失（按规则）。在外面跑超过 1 分钟后地上就没有东西了，重新运行菜单生成场景即可。
- 上下两个门正对着，从车里往上或往下直走，会直接穿过整辆车。

**怎么试玩**
1. 菜单 `MMF → Build Prototype Scene` → Play → 点一下 Game 窗口。
2. 你在餐车里，镜头比较近。从上门或下门走出去，镜头会慢慢拉远；走回车里会拉近。
3. 去地图边角，看镜头会不会停住、会不会被背包栏挡住；顺便去各处捡测试物品。

---

## 2026-11-15 · T002 · 背包、选格、自动捡起、Q 丢弃、掉落物

**做了什么**（Codex 编写，Claude 审查通过，修了 1 轮）
- `ItemDefinition`（ScriptableObject）：物品 id、中文名、占位颜色。资源 `Data/Items/MonsterMeat`（怪肉，红）、`Mushroom`（蘑菇，米色）。
- `BackpackModel`：纯 C# 的背包规则（5 格、每格叠 3、先叠同类再放空格、满了放不下、Q 丢 1 个、选格不循环）。
- `PlayerBackpack`：挂在 Player 上，负责自动捡起（0.5 单位）、丢弃（2 秒内不能捡回、60 秒消失）和头顶图标。🟡 数值都在 Inspector 里可调。
- `WorldItem`：地上的物品，带计时。
- `BackpackBar`：屏幕下方正中间的 5 格背包栏（uGUI，LegacyRuntime 字体，中文正常显示）。
- 输入新增 `SelectSlot1–5`（1–5 键）、`ScrollSlot`（滚轮）、`Drop`（Q）。
- 场景生成器：加上背包栏和 8 个测试物品（怪肉 4、蘑菇 4），生成后自动检查引用。
- EditMode 测试 4 个（`Assets/_MMF/Tests/EditMode/`）。

**补丁 1：生成器把输入配置存成空值**
- 现象：连续生成场景 3 次，有 2 次 `PlayerInputReader._controls` 为空（T001 的偶发问题也是这个原因）。
- 原因：生成器在 `NewScene` 之前加载了 InputActionAsset，新建场景时它被 Unity 卸载了，引用变成已销毁的对象。
- 修法：所有资源改到新建场景之后再加载；保存后从磁盘重新打开场景，再检查一遍引用。

**审查 / 实测（Claude 用 Unity CLI 在编辑器里验证）**
- 编译 0 错误 0 警告；4 个 EditMode 测试全部通过。
- 连续生成场景 5 次，引用都正常，Console 没有报错。
- Play 实测：
  - 走过 8 个物品，结果 `[怪肉x3][怪肉x1][蘑菇x3][蘑菇x1][空]`。
  - 滚轮下滚到下一格，两头不循环。
  - Q 丢 1 个，约 1.3 秒时还捡不回，2 秒后自动捡回；选中空格时按 Q 没反应。
  - 丢下的物品约 60 秒后消失。
  - 头顶图标跟着选中格变化，选中空格时隐藏。
  - 背包栏截图里中文显示正常。
- 实测时是用脚本直接移动 Player、调用选格和丢弃的，**没有用真的键盘和滚轮**，这部分要你试玩确认。

**发现但没改的地方**（等你决定）
- 选中格的背景是黄色，里面蘑菇的米色色块和白字看不太清。
- Player 能走到画面最下面，会被背包栏挡住。

**怎么试玩**
1. Unity 里打开 `Assets/_MMF/Scenes/Prototype.unity`（已经生成好）。
2. Play，先点一下 Game 窗口：
   - 走向红色（怪肉）、米色（蘑菇）小方块，会自动捡起。
   - 按 1–5 或滚动滚轮切换格子。
   - 按 Q 丢 1 个，站着不动等 2 秒会自动捡回。
3. 想重新测：菜单 `MMF → Build Prototype Scene`。

---

## 2026-11-15 · T001 · 项目骨架 + 原型场景 + Player 移动

**做了什么**（Codex 编写，Claude 审查通过）
- 建立 `Assets/_MMF/` 目录、运行时程序集 `MMF.Runtime` 和编辑器程序集 `MMF.Editor`。
- 输入资源 `MMFControls.inputactions`：目前只有 `Move`（WASD）。
- `PlayerInputReader` 读取键盘输入，`PlayerMovement` 负责移动。两者分开，方便以后接网络联机。
- 移动参数：最高速度 5，加速 0.1 秒，减速 0.1 秒，斜向不会更快。三个值都能在 Inspector 里调。
- `PrototypeArena`：地面和四面看不见的墙自动贴合镜头可见范围，换窗口比例也不会走出画面。
- 菜单 `MMF/Build Prototype Scene`：自动生成 `Assets/_MMF/Scenes/Prototype.unity`，包括镜头、2D 全局光、地面、边界和 Player。

**审查**
- 代码符合 `AGENTS.md`：命名空间、目录、参数可调，`Update` 里没有 Find 或 GetComponent。
- `unity recompile`：0 错误 0 警告。
- 场景生成器连续运行两次都成功，场景里是 5 个根物体：Main Camera、Global Light 2D、Ground、Bounds、Player。Player 组件齐全，四面墙在画面外侧。
- 还没验证：实际按键移动的手感，要你试玩确认。

**改动文件**：`Assets/_MMF/**`（脚本、asmdef、输入资源、场景、占位贴图），以及 Unity 自动生成的 `ProjectSettings/SceneTemplateSettings.json`。

**怎么试玩**
1. 在 Unity 里打开 `Assets/_MMF/Scenes/Prototype.unity`（已经生成好，也可以重新运行菜单 `MMF → Build Prototype Scene`）。
2. 按 Play，先点一下 Game 窗口，再用 WASD 移动橙色方块。
3. 应该看到：可以 8 个方向移动，起步和停下有一点点顺滑感，走到画面边缘会被挡住。

**遗留问题**：见下面的补丁。

**补丁（同日）**：用户按 Play 后，Console 报错 `PlayerInputReader requires the MMFControls input asset.`，WASD 没有反应。
- 原因：第一次生成场景时，Player 身上的输入配置引用被存成了空值。生成器代码本身没问题，现在重新生成就正常了。推测是第一次生成时，输入资源还在被 Unity 导入，但没能完全确认。
- 处理：重新运行 `MMF/Build Prototype Scene`，已确认场景文件里引用正确，并提交了修好的场景。
- 如果以后又出现同样的报错，重新运行一次这个菜单就行。如果反复出现，再派 Codex 给生成器加一道检查。

---

## 2026-11-15 · T000 · 搭建工作流

**做了什么**
- 初始化 Git（只在本地），加了 Unity 用的 `.gitignore` / `.gitattributes`。
- `CLAUDE.md`：分工和审查规则（Claude 写文档、派任务、审查；Codex 写代码）。
- `AGENTS.md`：Codex 的代码规范、目录结构、禁区、回报格式。
- `docs/GDD.md`：原型设计 v0.1，以企划书为基础，补了详细玩法和初版数值。
- `docs/tasks/_TEMPLATE.md`：任务说明书模板。

**怎么试玩**：还没有可玩内容。

**下一步**：T001，项目骨架 + 自动生成原型场景 + 双人移动。
