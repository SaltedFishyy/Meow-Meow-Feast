## 完成情况
- ❌ Unity 验收未完成。使用 Unity 自带编译器独立编译 Runtime、Editor、EditMode 测试程序集，均无报错、无警告。尚未生成场景及运行测试。
- ✅ 失败结算代码已完成，显示本局猫币，按 R 回营地。待 Play 验证。
- ✅ 通关结算代码已完成，显示本局猫币，按 R 重新开始战斗。待 Play 验证。
- ❌ 营地完整循环尚未实测。已在加载场景前恢复 `Time.timeScale = 1`。

## 改动文件
- `Assets/_MMF/Scripts/UI/GameOverScreen.cs` — 增加猫币显示、胜负提示及场景跳转分支。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 增加居中的 Run Coins 文字，绑定三个新增引用。

## 疑问
无。

## 决定 / 假设
- 结算时只读取 `RunCoins.Earned`，沿用现有奖励计算和存档机制。
- 保留 `OnDestroy` 的时间恢复逻辑作为保障。

## 用户需要在 Unity 里做的事
1. **先运行 `MMF → Build Prototype Scene` 三次**，更新场景并检查引用。
2. 运行 EditMode 测试。
3. 打开 `Camp.unity`，按 Play → 出发 → 输掉 → 按 R 回营地 → 升级 → 再出发。
4. 通关三站，确认按 R 直接重新开始战斗。

## 已知问题 / 未完成
电脑控制工具未获准操作 Unity，因此 `Prototype.unity` 尚未重新生成，新增引用尚未写入场景。**生成场景前请勿直接试玩新版结算。**

未修改营地场景、数值资产或其他指定范围外文件。