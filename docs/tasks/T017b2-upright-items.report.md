## 完成情况
- ❌ 编译通过，Runtime、Editor、EditMode 测试程序集均为 0 错误、0 警告。尚未完成场景生成 3 次及 EditMode 测试运行。
- ✅ 场景蘑菇、团子掉落、Q 丢弃、右键投掷均已接入立绘和脚下影子。
- ✅ 保留拾取、消失、平移、滑动、反弹和喂食逻辑，待 Play 验证。
- ✅ 物品与角色使用相同的脚底排序方式，待 Play 验证遮挡。
- ✅ 角色和物品共用 `UprightVisual.Create()`，没有重复的立绘创建逻辑。

## 改动文件
- `Assets/_MMF/Scripts/Core/UprightVisual.cs` — 新增共享立绘及影子创建方法。
- `Assets/_MMF/Scripts/Player/WorldItem.cs` — 改用子物体图片，删除根图片依赖。
- `Assets/_MMF/Scripts/Player/ThrownItem.cs` — 改用立绘，保持原有平面碰撞尺寸。
- `Assets/_MMF/Scripts/Player/PlayerBackpack.cs` — 更新丢弃及投掷物创建方式。
- `Assets/_MMF/Scripts/Combat/MonsterDrops.cs` — 更新掉落物创建方式。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 角色和蘑菇共用创建方法，配置运行时影子引用。

## 疑问
无。

## 决定 / 假设
- 投掷碰撞尺寸使用原始 Sprite 尺寸乘以物品大小计算，避免镜头倾角影响碰撞。
- 物品使用 XYZ 等比缩放，避免立绘旋转后变形。
- 保留原有数值修改，六个脚本均保持 LF 换行。

## 用户需要在 Unity 里做的事
1. **先运行 `MMF → Build Prototype Scene`，连续生成 3 次。**
2. 在 Test Runner 运行全部 EditMode 测试。
3. Play，检查蘑菇立绘、脚下影子和前后遮挡。
4. 打团子、捡掉落、Q 丢、右键扔，检查反弹、喂食和到期消失。

## 已知问题 / 未完成
电脑操作工具未获准控制 Unity，因此 `Prototype.unity` 尚未重新生成，未执行 EditMode 测试及 Play 验收。现有场景需要重新生成才能使用新增的影子引用。