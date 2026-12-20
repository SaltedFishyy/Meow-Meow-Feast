## 完成情况
- ✅ 使用 Unity 自带的 Roslyn 编译 `MMF.Editor`，0 错误、0 警告。重复加载方法及旧的静态引用已移除。
- ❌ 场景快照尚未实际对比。已验证 6 个共用方法内容不变，18 处数值加载调用的类型、文件名及顺序一致。
- ❌ 未运行 EditMode 测试，已知 3 个队友叉子测试未改动。

## 改动文件
- `Assets/_MMF/Editor/SceneBuild/BuildAssets.cs` — 新增资源共用方法、路径常量及泛型数值加载方法。
- `Assets/_MMF/Editor/SceneBuild/BuildObjects.cs` — 新增 3 个场景物体共用方法。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 删除已搬迁的方法及重复加载逻辑，改用共用方法。
- `Assets/_MMF/Editor/CampSceneBuilder.cs` — 删除独立加载方法，改用共用方法，保留原有界面方法。

## 疑问
- 无。

## 决定 / 假设
- 原型生成器实际有 11 个独立加载方法和 1 处内联 `CustomerTuning` 加载逻辑，全部统一处理。
- 使用 `using static` 保留原有调用形式。
- 保留原文件换行符及 BOM 状态。

## 用户需要在 Unity 里做的事
- 等待 Unity 完成脚本导入。
- 重新生成两个场景并进行快照对比。
- 运行全部 EditMode 测试。

## 已知问题 / 未完成
- 按项目规则未启动 Unity batchmode，场景及测试验收待完成。
- 未修改现有场景、数值资源或其他范围外文件，未进行 T030b 拆分。