## 完成情况

- ✅ 已实现营地生成器，包含地面、四面隐形墙、篝火、餐车和玩家。
- ✅ 已接入 WASD 移动和空格冲刺，不包含攻击、背包或互动功能。
- ✅ 已实现固定铺满镜头，实时响应窗口比例和俯角变化。
- ✅ 已添加营地宽高数值，默认 16 × 12，保留并隐藏原菜单。
- ✅ 运行时、编辑器及测试程序集编译通过，无报错、无警告。
- ❌ 尚未实际生成场景、连续运行三次生成器或执行 EditMode 测试。
- ❌ 尚未完成营地试玩及战斗场景回归验证。

## 改动文件

- `Assets/_MMF/Scripts/Data/CampTuning.cs` — 添加营地宽高。
- `Assets/_MMF/Scripts/Camp/CampPlayerInput.cs` — 新增营地专用输入。
- `Assets/_MMF/Scripts/Core/FixedAreaCamera.cs` — 新增固定铺满镜头。
- `Assets/_MMF/Editor/CampSceneBuilder.cs` — 生成可走动的营地，隐藏菜单。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 仅将七个复用辅助方法改为 `internal static`，方法内容不变。

## 疑问

无。

## 决定 / 假设

- 使用 `Instantiate` 克隆输入资源，与战斗输入的实现一致。
- 镜头按任务说明取两个方向中较小的正交尺寸，确保画面不会露出营地外区域。
- 复用战斗场景的立体显示、阴影、精灵加载及数值加载方法。

## 用户需要在 Unity 里做的事

1. 等待 Unity 完成脚本编译。
2. 运行 `MMF → Build Camp Scene`。
3. 打开 `Camp.unity`，设置 Game 窗口为 16:9，按 Play。
4. 使用 WASD 移动、空格冲刺，检查边界及篝火、餐车碰撞。

## 已知问题 / 未完成

电脑操作工具未获准访问 Unity，因此 **`Camp.unity` 尚未重新生成**，实际试玩和测试结果仍待验证。

未修改战斗场景、已有数值资产或输入配置。篝火升级和餐车出发按任务要求留到后续阶段。