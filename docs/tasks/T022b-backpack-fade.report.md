## 完成情况
- ❌ 编译无报错、无警告。尚未完成场景生成 3 次、序列化引用检查及 EditMode 测试运行。
- ✅ 已实现图片重叠时背包栏在 0.15 秒内淡至 0.35，离开后恢复不透明。
- ✅ 仅检测立绘图片，排除影子和隐藏、未激活的对象。
- ✅ 仅修改 `CanvasGroup.alpha`，保留原有选格和拖放逻辑。
- ✅ 原有立绘朝向、位置和缩放逻辑均未修改。

以上功能已完成代码检查，尚未进行 Play 实测。

## 改动文件
- `Assets/_MMF/Scripts/UI/BackpackBarFade.cs` — 新增重叠检测及淡入淡出。
- `Assets/_MMF/Scripts/Core/UprightVisual.cs` — 新增只读启用列表和图片属性。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 添加淡化组件、引用和效果参数。

## 疑问
- 无。

## 决定 / 假设
- 在立绘更新后执行重叠检测，投影图片包围盒的八个角。
- 使用非缩放时间控制淡化，复用数组，避免每帧产生垃圾。

## 用户需要在 Unity 里做的事
1. 运行 `MMF/Build Prototype Scene`。
2. 按 Play，走到左下角背包栏后面，观察淡化和恢复效果。
3. 检查半透明时的选格及双向拖放。

## 已知问题 / 未完成
- 电脑操作工具未获准访问 Unity 窗口，因此 `Prototype.unity` 尚未重新生成，编辑器验收未完成。
- 未修改数值资产、下墙或镜头边界。