## 完成情况
- ✅ 编译通过，运行时、编辑器和 EditMode 测试程序集均无报错、无警告。
- ❌ 尚未实测连续生成场景 3 次及序列化引用完整性。已实现已有锅台占位图不重复生成。
- ❌ EditMode 测试程序集编译通过，尚未执行测试。
- ✅ 已实现锅台立式卡片、亮顶面、暗正面、地面影子及前沿对齐。
- ✅ 已实现后沿排序，与人物使用相同的站立层。
- ✅ 食物挂到 `Surface` 中心，锅的大画面位置保持不变。
- ✅ 已实现搬起隐藏影子、放下恢复影子，保留原有放置预览、红叉及碰撞逻辑。

以上画面和交互效果仍需 Play 验收。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

| 文件 | 改动 |
|---|---|
| `Scripts/Core/FurnitureVisual.cs` | 新增通用家具卡片脚本 |
| `Editor/SceneBuild/Prototype/PrototypeFurniture.cs` | 新增灰度占位图及家具创建方法 |
| `Editor/SceneBuild/Prototype/PrototypeCooking.cs` | 修改锅台、食物和放置预览的创建 |
| `Scripts/Cooking/FryingStation.cs` | 搬运时切换影子显示 |
| `Scripts/Player/PlayerInteractor.cs` | 删除 `_stationRenderer`、`_placementAlpha` 和每帧外观复制代码 |

## 疑问
无。

## 决定 / 假设
- 将后沿排序点与前沿旋转点分开，避免卡片转向镜头时改变排序位置。
- 锅台占位图按像素取整为 64×68，顶面 45 像素，正面 23 像素。
- 使用 Unity 自带的 Roslyn 编译器进行独立编译验证。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行 `MMF → Build Prototype Scene` 更新场景和占位图。
2. 打开 `Prototype.unity`，按 Play 进车，检查左上角锅台的高度、影子和前后遮挡。
3. 煎食物，检查台面食物和锅的大画面。
4. 搬起锅台，检查影子、半透明预览、红叉及放下效果。

## 已知问题 / 未完成
- 尚未执行 Unity 场景连续生成、EditMode 测试和 Play 实机验收。
- 未修改场景、已有数值资产、餐桌、座位或 `LocalPackages/`。原有文件换行符保持不变。