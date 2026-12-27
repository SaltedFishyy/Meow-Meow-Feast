## 完成情况
- ✅ Runtime、Editor、EditMode 测试程序集编译通过，零报错、零警告。
- ❌ 生成器连续运行 3 次及序列化引用检查，尚未在 Unity 中验证。
- ❌ EditMode 测试尚未实际运行。
- ✅ 已实现四个独立菜位，等待中的菜保持 55% 亮度，透明度不变。
- ✅ 已实现当前菜恢复原色，黄色进度条跟随当前菜，吃完自动切换。
- ❌ 满座时的遮挡和不同菜品的辨识度，待 Play 实测。

## 改动文件
- `Scripts/UI/DiningTableView.cs` — 显示四份菜及一条跟随进度条。
- `Editor/SceneBuild/Prototype/PrototypeSeats.cs` — 生成四份菜及各自的影子，绑定序列化引用。
- `Scripts/Truck/DiningTable.cs` — 将 `CurrentDish` 改为私有。
- `Tests/EditMode/DiningTableTests.cs` — 改用 `CurrentSlot` 和 `DishAt` 断言。

以上文件均位于 `Assets/_MMF/` 下，保留原换行符和 BOM。

## 疑问
无。

## 决定 / 假设
- 使用桌面中心的地面坐标 ±0.5 格定位，由现有镜头自然投影。
- 进度条宽 0.7 格，中心位于菜底部上方 0.48 格。
- 保留原有直立显示、影子和绘制层级。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行 `MMF → Build Prototype Scene` 更新场景。
2. 打开 `Prototype.unity`，按 Play，没人坐时放四份菜，确认全部暗显。
3. 绑一个顾客，确认第一份变亮、进度开始，吃完切换下一份。
4. 坐满四人，检查菜和各进度条是否互相遮挡。

## 已知问题 / 未完成
- 尚未完成 Unity 内的生成器、EditMode 和 Play 验收。
- 未修改场景、数值资产或吃饭规则。