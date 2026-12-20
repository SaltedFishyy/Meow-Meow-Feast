## 完成情况
- ❌ 编译与场景验收：运行时、编辑器、EditMode 测试程序集独立编译通过，无报错无警告。新增 6 个测试全部通过。尚未完成场景生成 3 次及全量 EditMode 测试。
- ✅ 营地数值组新增 4 个升级参数，默认值符合说明书。
- ✅ 0 级加成测试通过，保持原有血量、速度和伤害。
- ✅ 混合等级测试通过，预期玩家 7 格血、餐车 120 血、走路速度 ×1.1、武器伤害 ×1.3。临时减速独立相乘，流血包含伤害加成。
- ✅ 复活逻辑已使用加成后的最大血量。

以上游戏内效果尚未实机验证。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Data/CampTuning.cs` — 新增 4 个每级数值。
- `Scripts/Camp/CampBonuses.cs` — 新增加成计算。
- `Scripts/Camp/CampUpgradeApplier.cs` — 新增开局读档并应用升级。
- `Scripts/Player/PlayerHealth.cs` — 开局和复活应用血量加成。
- `Scripts/Truck/TruckHealth.cs` — 应用餐车血量加成。
- `Scripts/Player/PlayerMovement.cs` — 新增独立的走路速度倍数。
- `Scripts/Combat/WorkshopWeaponController.cs` — 新增伤害倍数属性。
- `Scripts/Combat/MonsterSkillTarget.cs` — 直接伤害和流血应用倍数。
- `Editor/PrototypeSceneBuilder.cs` — 添加升级应用器及 5 个引用。
- `Tests/EditMode/CampBonusesTests.cs` — 新增 6 个测试用例。

## 疑问
无。

## 决定 / 假设
- 使用 `readonly struct` 计算加成，独立于 Unity 资产。
- 应用器执行顺序为 `-200`，早于两个血量组件的默认初始化顺序。
- 每局开局读取一次升级数值，修改后下一局生效。
- 保留原有冲刺、基础 `MaxSpeed` 和伤害小数累积逻辑。

## 用户需要在 Unity 里做的事
1. 等待 Unity 编译完成，运行 **MMF → Build Prototype Scene**。
2. 在营地购买升级，点击“出发”。
3. 检查左上角血格、顶部餐车血量、走路速度和团子受到的伤害。
4. 倒地复活后检查是否恢复到升级后的满血。

## 已知问题 / 未完成
- 电脑操作工具两次拒绝访问 Unity 编辑器，因此 `Prototype.unity` 尚未重新生成。**必须运行一次生成器，升级才能在现有战斗场景生效。**
- 尚未验证连续生成 3 次的序列化引用、全量 EditMode 测试及 Play 实机表现。
- 未修改已有数值资产、武器包、营地场景或项目设置。