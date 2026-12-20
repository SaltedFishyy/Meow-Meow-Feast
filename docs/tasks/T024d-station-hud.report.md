## 完成情况
- ❌ Unity 自带编译器编译通过，零报错、零警告。尚未完成场景生成 3 次及 EditMode 测试运行。
- ✅ 已实现「已净化 0/5　第 1/3 站」显示，站数和净化目标动态更新，待 Play 验证。
- ✅ 已实现过站清除地面掉落物和空中投掷物，不操作背包、锅和手持物品，待 Play 验证。
- ✅ 第 1 站明确跳过清理逻辑，保留已有掉落物。

## 改动文件
- `Assets/_MMF/Scripts/UI/PurifyProgressLabel.cs` — 增加站数显示及事件订阅。
- `Assets/_MMF/Scripts/Run/StationCleanup.cs` — 新增过站清理组件。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 添加清理组件并填写引用。

## 疑问
- 无。

## 决定 / 假设
- 倒序遍历掉落物，先停用再销毁。
- 仅在过站时查找投掷物，无每帧查找。
- 缺少 `RunController` 或路线尚未初始化时，保留原来的净化文字。

## 用户需要在 Unity 里做的事
1. 等待脚本导入，连续运行 3 次 `MMF/Build Prototype Scene`。
2. 按 Play，确认开局显示「第 1/3 站」。
3. 打赢一站并选路，确认显示「第 2/3 站」，地面和空中物品消失，背包、锅及手持物品保留。
4. 运行 EditMode 测试，核对已知的 3 个队友叉子测试。

## 已知问题 / 未完成
- 自动审批拒绝了 Unity 窗口操作，原因为电脑操作工具未获准使用 Unity。
- 因此 `Prototype.unity` 尚未重新生成，序列化引用、EditMode 测试和 Play 表现尚未实际验证。
- 未修改受限制的数值资产及其他文件。