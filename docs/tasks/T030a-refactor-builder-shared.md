# T030a — 整理：场景生成器的共用方法抽出来

> 给 Codex：先读 `AGENTS.md`，再读本说明书。
> **整理任务（用户 2026-12-19 同意）**：只整理，**不加功能，生成出来的场景必须和原来完全一样**。共 2 步：a 抽共用方法（这次）→ b 把 `PrototypeSceneBuilder` 按区域拆成几个文件。
> 背景：`Assets/_MMF/Editor/PrototypeSceneBuilder.cs` 1116 行。里面有 12 个几乎一样的 `Load*Tuning()`；`CampSceneBuilder` 用 `using static MMF.Editor.PrototypeSceneBuilder` 借它的辅助方法。

## 目标
1. 新 `Assets/_MMF/Editor/SceneBuild/BuildAssets.cs`（`internal static class BuildAssets`，命名空间 `MMF.Editor`），放**资源相关**的共用方法：
   - `T LoadOrCreateTuning<T>(string fileName) where T : ScriptableObject`：路径 `Assets/_MMF/Data/Tuning/<fileName>.asset`；文件夹不存在就建；能读到就返回；**文件存在但读不到就抛异常**（不覆盖用户调过的值）；不存在才用默认值新建。
   - `EnsureFolder`、`LoadPlaceholder`（连同它用到的常量）、`SetReference`。
   - 常用路径常量（方块 / 圆形占位图、输入文件路径），两个生成器都用这里的，不再各写一份。
2. 新 `Assets/_MMF/Editor/SceneBuild/BuildObjects.cs`（`internal static class BuildObjects`），放**场景物体相关**的共用方法：`CreateSprite`、`CreateWall`、`CreateUprightVisual`（原样搬过来）。
3. `PrototypeSceneBuilder.cs`：删掉被搬走的方法；12 个 `Load*Tuning()` 全部换成 `BuildAssets.LoadOrCreateTuning<T>("XxxTuning")`（文件名和原来一样）；调用处改成用 `BuildAssets.` / `BuildObjects.`（或 `using static`）。原来是 `internal` 给营地用的方法，搬走后 `PrototypeSceneBuilder` 里不再需要 `internal`。
4. `CampSceneBuilder.cs`：去掉 `using static MMF.Editor.PrototypeSceneBuilder`，改用 `BuildAssets` / `BuildObjects`；它自己的 `LoadTuning()` 也换成 `BuildAssets.LoadOrCreateTuning<CampTuning>("CampTuning")`；输入文件路径用共用常量。营地自己的界面小方法（`Rect` / `Label` / `CreateButton` / `CreateRow`）**不动**。
5. 搬方法时**内容原样**，只改访问修饰符和调用方式。不顺手改别的逻辑、不改生成出来的物体、名字、数值、顺序。

## 验收标准
- [ ] 编译无报错无警告；`PrototypeSceneBuilder` 和 `CampSceneBuilder` 里不再有 `Load*Tuning` 这种重复方法，也没有 `using static MMF.Editor.PrototypeSceneBuilder`
- [ ] 两个场景生成出来和整理前**完全一样**（Claude 会用快照逐行对比，除了 Unity 内部编号）
- [ ] 全部 EditMode 测试结果和原来一样（除了已知 3 个队友叉子测试）

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Editor/SceneBuild/BuildAssets.cs` | 新增 | 资源共用方法 |
| `Assets/_MMF/Editor/SceneBuild/BuildObjects.cs` | 新增 | 场景物体共用方法 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 删搬走的方法、改调用 |
| `Assets/_MMF/Editor/CampSceneBuilder.cs` | 修改 | 改用共用方法 |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `Assets/_MMF/Scripts/`、`Assets/_MMF/Scenes/`、`Assets/_MMF/Data/`、`Assets/_MMF/Editor/WeaponWorkshop/`、`Assets/_MMF/Editor/TuningWindow.cs`、`LocalPackages/`、`ProjectSettings/`、`Packages/`
- 这次**不做**：把 `PrototypeSceneBuilder` 按区域拆文件（b）
- 有不清楚的地方写进回报的"疑问"
