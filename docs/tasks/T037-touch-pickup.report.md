## 完成情况

- ✅ 编译检查通过，Runtime、Editor、EditMode 测试程序集均无报错、无警告。生成器连续运行 3 次尚未验证。
- ✅ 新增的 14 个拾取测试全部通过，完整 EditMode 测试尚未运行。
- ✅ 已实现图片接触拾取，支持上下不对称的拾取范围和镜头俯角变化。
- ✅ 已实现隔墙阻挡，车门开口可以正常拾取。
- ✅ 保留丢弃等待、背包容量、倒地限制和蘑菇拾取逻辑。
- ✅ 背包数值已换成额外拾取范围，默认值为 0，旧属性已删除。

## 改动文件

均位于 `Assets/_MMF/` 下。

| 文件 | 改动 |
|---|---|
| `Scripts/Player/PickupTouch.cs` | 新增图片接触判定 |
| `Scripts/Player/PlayerBackpack.cs` | 修改拾取判断，增加墙体阻挡 |
| `Scripts/Player/WorldItem.cs` | 增加图片尺寸只读属性 |
| `Scripts/Data/BackpackTuning.cs` | 删除 `_pickupRadius` 和 `PickupRadius`，增加新数值 |
| `Editor/PrototypeSceneBuilder.cs` | 复用投掷系统的墙体引用 |
| `Tests/EditMode/PickupTouchTests.cs` | 新增 14 个测试用例 |

## 疑问

无。

## 决定 / 假设

- 使用图片自身尺寸和世界缩放计算接触范围。
- 使用线段与轴对齐矩形相交判断墙体阻挡。
- 接触边界保留 `0.000001` 的浮点误差容差，避免刚好碰到时漏判。

## 用户需要在 Unity 里做的事

1. 由 Claude 更新 `.asset`，运行 `MMF/Build Prototype Scene` 重新生成场景。
2. 打开 `Prototype.unity` 按 Play，打死动物后走近掉落的肉，确认身体碰到就能捡起，蘑菇同理。
3. 验证隔墙、车门、Q 丢弃等待和背包满时的表现。

## 已知问题 / 未完成

- 未在 Unity 内执行完整 EditMode、连续三次生成场景及 Play 实测。新增测试通过 Unity 自带编译器和 Mono 独立验证。
- 未修改场景、`.asset`、`LocalPackages/`，原文件换行符保持不变。