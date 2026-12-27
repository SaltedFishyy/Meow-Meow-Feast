## 完成情况
- ✅ Runtime、Editor、EditMode 三个程序集离线编译通过，零报错、零警告。
- ❌ 尚未在 Unity 中连续运行生成器 3 次，序列化引用已静态检查。
- ❌ 新增的 5 个测试全部离线通过，未运行完整 EditMode 测试集。
- ✅ 实现默认 3 只白色动物，在车外游荡，不具备攻击组件。
- ✅ 实现武器直接命中后加速逃跑，重复命中重新计时，流血不触发逃跑。
- ✅ 实现死亡必掉 1 块怪肉、独立计时 30 秒重生、出生距离玩家至少 6 格。
- ✅ 移除共用丧尸模板的掉落组件，保留五只团子的掉落组件。
- ✅ 保留顾客和丧尸原有移动逻辑。
- ❌ 上述玩法尚未进行 Unity Play 实测。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Combat/AnimalRoaming.cs` — 新增游荡、逃跑选点和计时。
- `Scripts/Combat/AnimalSpawner.cs` — 新增动物生成和独立重生。
- `Scripts/Data/ForageTuning.cs` — 增加指定的五项数值。
- `Scripts/Combat/Monster.cs` — 接入动物移动和速度。
- `Scripts/Combat/MonsterSkillTarget.cs` — 接入直接命中通知。
- `Editor/SceneBuild/Prototype/PrototypeForage.cs` — 添加动物模板、定义和掉落表生成逻辑。
- `Editor/PrototypeSceneBuilder.cs` — 调用动物生成器。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 移除丧尸模板的掉落组件。
- `Tests/EditMode/AnimalRoamingTests.cs` — 新增五个测试。

## 疑问
无。

## 决定 / 假设
- 每只动物复用自己的实例，独立记录死亡时间。
- 逃跑优先选择远离玩家且第一段路线不迎向玩家的目标。角落没有理想目标时，选择尽量避开玩家的出口。
- 新数值资产仅在生成器发现缺失时创建。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行 `MMF/Build Prototype Scene` 更新场景，连续运行三次检查生成结果。
2. 运行完整 EditMode 测试。
3. 打开 `Prototype.unity`，按 Play，找到白色动物，打它观察逃跑，追上打死后捡肉，回车里煎。
4. 检查动物重生时间、距离，以及两种丧尸死亡后均无掉落。

## 已知问题 / 未完成
- 尚未完成 Unity 场景生成与 Play 验收，包括持续 60 秒的移动观察。
- 未手改场景、已有数值资产或 `LocalPackages/`。
- 仅修改指定的九个文件，`git diff --check` 通过，未提交 Git。