## 完成情况
- ❌ 编译无报错、无警告。Unity 编辑器操作权限受限，未完成场景生成 3 次、序列化引用检查及 EditMode 测试。
- ✅ 下墙已移至地图下边缘外，固定镜头和背包栏半透明逻辑保持不变。
- ✅ 车外跟随镜头下边界已按实际镜头大小额外下移一个背包栏高度，上、左、右边界不变。
- ✅ 车里镜头及进出车缩放逻辑保持不变。
- ❌ 怪物、顾客仍受地图碰撞墙限制，尚未进行 Play 实测。

## 改动文件
- `Assets/_MMF/Scripts/Core/MapBounds.cs` — 调整下墙位置，删除 `_bottomMargin`、`_follow`。
- `Assets/_MMF/Scripts/Core/FollowCamera.cs` — 调整车外跟随下边界，删除不再使用的 `OutsideSize` 属性。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 删除 `_follow` 引用赋值。

## 疑问
无。

## 决定 / 假设
- 使用经过地图尺寸限制后的 `_size` 计算下移距离。
- 未增加 LateUpdate 内存分配，未修改数值资产。

## 用户需要在 Unity 里做的事
1. 运行 `MMF/Build Prototype Scene`，连续生成 3 次，运行全部 EditMode 测试。
2. 按 Play，验证固定镜头下能走到地图最下边，左下角背包栏变半透明。
3. 在 `MMF → 数值 → 镜头` 将车外镜头大小改为 8，取消「车外镜头固定」，验证镜头下移效果。
4. 验证进出车缩放及怪物、顾客的地图边界。

## 已知问题 / 未完成
- Unity 编辑器拒绝电脑操作权限，因此 `Prototype.unity` 尚未重新生成，Play 验收未执行。
- 已使用 Unity 自带编译器完成运行时、编辑器及 EditMode 测试程序集编译，全部通过。`git diff --check` 通过。