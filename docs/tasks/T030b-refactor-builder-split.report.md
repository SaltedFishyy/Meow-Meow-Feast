## 完成情况
- ✅ 使用 Unity 现有编译参数独立编译 `MMF.Editor`，无报错、无警告。
- ✅ 主文件从 905 行缩短至 232 行，按要求拆成 5 个区域类。
- ❌ 两个场景尚未进行快照对比。已逐一比对全部 25 个方法，排除访问修饰符和调用类名后，内容完全一致，调用顺序未变。
- ❌ 尚未运行 Unity EditMode 测试。

## 改动文件
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 保留主流程及指定方法，删除已搬走的方法和无用 using。
- `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 新增，怪物、顾客、掉落。
- `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypePlayer.cs` — 新增，玩家、镜头。
- `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypeCooking.cs` — 新增，煎锅台、锅的画面。
- `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypeHud.cs` — 新增，背包栏、血条、路线图、结算画面。
- `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypeItems.cs` — 新增，食材数据。

## 疑问
无。

## 决定 / 假设
- 跨区域调用统一使用显式类名，仅跨类调用的方法改为 `internal`。
- 所有文件保持 LF 换行、UTF-8 无 BOM。
- 未修改清单以外的文件。

## 用户需要在 Unity 里做的事
- 等待 Unity 导入新脚本，运行场景生成菜单并进行快照对比。
- 运行全部 EditMode 测试。

## 已知问题 / 未完成
- 尚待确认场景快照及 EditMode 测试结果，包括已知的 3 个队友叉子测试。