## 完成情况

- ❌ **编译及测试**：Runtime、Editor、EditMode 测试程序集均编译通过，0 报错、0 警告。生成器引用静态检查通过，尚未完成三次场景生成及 EditMode 实测。
- ✅ **数值窗口**：已删除顾客组的净化目标，改用路线组的普通站 5、难站 6。
- ✅ **过站流程**：已实现暂停、选路、恢复游戏、重置顾客和团子、玩家回出生点。保留血量、背包、锅、选中物品和武器。
- ✅ **难站复活**：已接入 `HardRespawnMultiplier`，当前配置为 ×0.5。
- ✅ **通关**：最后一站完成后显示「通关」，保留按 R 重开机制。
- ✅ **失败**：餐车被摧毁时关闭路线图，保留原有失败结算。

以上玩法已完成代码实现，等待 Unity Play 实测。

## 改动文件

- `Scripts/Run/RunController.cs` — 新增三站流程控制器。
- `Scripts/Combat/PurifyGoal.cs` — 新增 `StartStation`，删除旧数值依赖及刷新逻辑。
- `Scripts/Data/CustomerTuning.cs` — 删除 `_purifyGoal` 和 `PurifyGoal`。
- `Scripts/Combat/CustomerSpawner.cs` — 新增 `ClearAll()`。
- `Scripts/Combat/MonsterSpawner.cs` — 新增复活倍率及 `ResetAll()`。
- `Scripts/UI/GameOverScreen.cs` — 改为监听整局通关事件。
- `Editor/PrototypeSceneBuilder.cs` — 接入流程控制器及相关引用。
- `Tests/EditMode/PurifyGoalTests.cs` — 增加目标 5、6 和跨站重置测试。

以上路径均位于 `Assets/_MMF/` 下。

## 疑问

无。

## 决定 / 假设

- `PurifyGoal` 在首次调用 `StartStation` 前使用安全默认目标 1。
- 清理顾客时跳过生成模板，复用现有事件解绑逻辑。
- 团子通过重新启用恢复满血，已确认 `Monster.OnEnable` 包含满血初始化。

## 用户需要在 Unity 里做的事

1. 运行 `MMF → Build Prototype Scene`，然后按 Play。
2. 喂饱 5 个顾客，点击路线图上亮着的点。
3. 检查下一站进度、顾客、团子和玩家位置，以及跨站物品和血量。
4. 打完第三站，确认显示「通关」，按 R 重开。

## 已知问题 / 未完成

- 电脑操作权限未允许访问 Unity 编辑器，因此 `Prototype.unity` 尚未由生成器更新，三次生成、EditMode 测试和 Play 验证尚未执行。
- 按任务范围，未实现站数 HUD 和清理地面掉落物，留给 T024d。
- 未修改现有数值资产、资源资产或项目设置。`git diff --check` 通过。