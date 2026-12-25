## 完成情况
- ✅ Runtime、Editor、EditMode 测试程序集均编译通过，无报错、无警告。
- ❌ 生成器连续运行 3 次及场景引用检查尚未实测。
- ❌ 已新增 4 项 EditMode 测试，尚未运行。
- ✅ 已实现座位异化后原地挣扎 2 秒、左右晃动、橙色文字提示及挣脱后恢复行动。
- ✅ 已实现挣扎期间正常扣血、闪白、死亡，禁止移动、攻击和击退。
- ✅ 非座位异化和波次丧尸默认不绑定，不显示提示。
- ✅ 保留原有异化计数和座位释放逻辑。

以上玩法已完成代码实现，尚待 Play 验证。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Combat/BoundZombie.cs` — 新增挣脱计时及绑定状态。
- `Scripts/UI/BoundZombieView.cs` — 新增身体晃动和文字提示。
- `Tests/EditMode/BoundZombieTests.cs` — 新增四项计时测试。
- `Scripts/Data/DiningTuning.cs` — 新增挣脱时间，默认 2 秒。
- `Scripts/Combat/Monster.cs` — 绑定期间阻止行动和击退。
- `Scripts/Combat/TurnedZombies.cs` — 根据座位状态启动绑定。
- `Scripts/Combat/CustomerSpawner.cs` — 传递异化前的座位状态。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 配置模板组件及文字引用。
- `Editor/PrototypeSceneBuilder.cs` — 传递镜头引用。

## 疑问
无。

## 决定 / 假设
- 使用游戏时间计算挣脱进度，实时读取餐桌数值。挣脱后调大秒数不会重新绑定。
- 只晃动身体 Sprite，碰撞体和阴影保持原位。
- 在受击和物理更新两个环节拦截击退，避免挣脱后残留位移。

## 用户需要在 Unity 里做的事
1. 由 Claude 使用生成器更新场景，连续运行 3 次检查保存结果。
2. 运行 EditMode 测试。
3. 打开 `Prototype.unity` 按 Play，绑好顾客后不喂饭，等待异化，检查挣扎提示、受击及挣脱后的追击。
4. 在 `MMF → 数值 → 餐桌` 中修改挣脱秒数，验证实时生效及 0 秒立即行动。

## 已知问题 / 未完成
- 尚未执行 Unity 场景生成、EditMode 测试和 Play 实测，无法确认实际验收结果。
- 未修改场景、已有数值资产或 `LocalPackages/`，未执行 Git 提交。