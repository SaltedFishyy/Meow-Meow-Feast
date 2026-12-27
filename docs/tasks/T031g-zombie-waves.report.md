## 完成情况
- ✅ 四个相关程序集独立编译通过，零报错、零警告。生成器已接好新增引用，尚未在 Unity 中连续生成 3 次。
- ❌ 已新增 10 个 EditMode 测试用例，编译通过，尚未运行测试。
- ✅ 已实现开局无团子，40 秒第 1 波 2 只，85 秒第 2 波 3 只，从地图边缘生成。
- ✅ 波次丧尸死亡不重生，上限 8 只，顾客变的丧尸独立计数，保留原有掉肉逻辑。
- ✅ 提示文字显示 2 秒，布局在「已救 / 变丧尸」下方。
- ✅ 已确认数值分组 16 未被占用，间隔和上限支持 Play 中实时调整。
- ✅ 游戏暂停后停止计时，重新加载场景后从第 1 波开始。

以上玩法已完成代码实现，尚未进行 Unity Play 实测。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Data/WaveTuning.cs` — 新增六项波次数值。
- `Scripts/Combat/ZombieWaves.cs` — 新增计时、数量限制、边缘取点和死亡销毁。
- `Scripts/UI/WaveNotice.cs` — 新增波次提示。
- `Tests/EditMode/ZombieWavesTests.cs` — 新增数量、上限、边缘取点及距离回退测试。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 停用旧刷怪组件和五只初始团子，接入波次。
- `Editor/SceneBuild/Prototype/PrototypeHud.cs` — 生成提示文字并接好引用。
- `Editor/PrototypeSceneBuilder.cs` — 传递波次组件引用。
- `Editor/WeaponWorkshop/CombatPrototypeBuilder.cs` — 副本恢复旧刷怪组件，移除波次及提示。

## 疑问（需要确认，没有就写"无"）
- 无。

## 决定 / 假设（仅限技术层面）
- 边缘取点最多随机尝试 16 次，失败时使用候选中距离玩家最远的位置。
- `DemoWeaponTests` 和 `PlayerDashTests` 均包含未激活物体的查找，并主动启用团子，现有查找方式兼容。
- 使用 Unity 现有编译参数进行独立编译，未启动 Unity batchmode。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行 `MMF → Build Prototype Scene` 更新场景。
2. 打开 `Prototype.unity`，按 Play，等待 40 秒观察第一波。
3. 边打边做饭，观察后续波次压力；可在 `MMF → 数值 → 丧尸波次` 调整数值。

## 已知问题 / 未完成
- 尚未验证连续生成 3 次、EditMode 全量测试及 Play 实际表现。
- 未手改场景、已有数值资产或 `LocalPackages/`，未提交 Git。