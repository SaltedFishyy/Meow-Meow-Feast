# T024a — 路线图的数据和规则（还没有画面）

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.12。
> "一局 3 站 + 路线图"第 1 步（共 3 步）。**这次只做 a：纯逻辑 + 数值文件 + 测试，游戏里还看不到变化。**

## 目标
有一个能随机生成"像《同舟共济》那样的路线图"的纯 C# 模型：几列站点、站点类型（普通 / 难）、连线、当前走到哪、下一步能去哪。数值放进新的数值文件"路线"组。

## 相关设计
- `docs/GDD.md` §5.12（路线图、普通 / 难、默认数值）

## 要做的事
1. **数值文件** `Assets/_MMF/Scripts/Data/RunTuning.cs`：`[TuningGroup("路线", 13)]`，`ScriptableObject`，字段都用 `[SerializeField, TuningLabel("…")]` + 只读属性，默认值（全部 🟡 暂定）：
   - 站数 `3`（`Min(1)`）
   - 中间每列几个点 `3`（`Min(1)`）——第 1 列以外、最后一列以外的列
   - 最后一列几个点 `2`（`Min(1)`）
   - 难站几率 `0.4`（`Range(0,1)`）
   - 普通站净化几个顾客 `5`（`Min(1)`）
   - 难站净化几个顾客 `6`（`Min(1)`）
   - 难站团子复活时间倍率 `0.5`（`Min(0.05f)`）
   - 标签写中文，参考 `CustomerTuning.cs` 的写法。
2. **模型** `Assets/_MMF/Scripts/Run/RouteMap.cs`（新文件夹，命名空间 `MMF.Run`，放进现有的 `MMF.Runtime` 程序集）：
   - `enum StationKind { Normal, Hard }`
   - 站点：所在列、列内序号、类型、去下一列的连线（目标站点序号列表）。用只读接口 / 属性暴露，外面不能改。
   - `static RouteMap Generate(RouteMapSettings settings, System.Random random)`：`RouteMapSettings` 是一个简单的结构体（站数、中间列点数、最后一列点数、难站几率），这样模型不依赖 `ScriptableObject`，测试好写；`RunTuning` 提供一个把自己转成 `RouteMapSettings` 的方法或属性。
   - 生成规则（GDD §5.12）：
     - 第 1 列 1 个点；中间列各 `中间每列几个点` 个；最后一列 `最后一列几个点` 个（站数 = 1 时只有第 1 列；站数 = 2 时第 2 列就是最后一列）。
     - 第 1 个点一定是普通；其他点按"难站几率"随机；**有 2 个以上点的列，至少一个普通、至少一个难**（随机结果不满足时，改掉其中一个，不要无限重抽）。
     - 连线：每个点只连到下一列"相邻"的点（按列内位置排，上下位置差不超过 1 格的算相邻；两列点数不同时按比例对齐，做法写进回报）。每个点连 1～2 条；**连线不交叉**；下一列每个点至少有一条线进来；每个点至少有一条线出去（最后一列除外）。
   - 走图：`Current`（当前站点，开局 = 第 1 列那个点）、`CurrentColumn`、`IsLastColumn`、`CanMoveTo(int index)`（只能去当前点连到的下一列的点）、`MoveTo(int index)`（不能去的返回 false 且不变）。
   - 不用 `UnityEngine.Random`，只用传进来的 `System.Random`（测试可以固定种子）。
3. **生成器**：`PrototypeSceneBuilder` 里照 `LoadVisualTuning()` 的写法加 `LoadRunTuning()`，在生成场景时调用一次，**只负责"没有就用默认值创建 `Assets/_MMF/Data/Tuning/RunTuning.asset`，有就不动"**。这次不放进场景里的任何组件。
4. **测试** `Assets/_MMF/Tests/EditMode/RouteMapTests.cs`：用很多个种子（例如 0～199）生成，检查：
   - 列数、每列点数对；第 1 个点是普通；有 2 个以上点的列至少一个普通一个难；
   - 每个点连 1～2 条、只连下一列、连线不交叉、下一列每个点都有线进来、除最后一列每个点都有线出去；
   - 难站几率 0 和 1 时也满足上面的"至少一个普通一个难"规则（不卡死）；
   - 站数 1、2、3、5 都能生成；
   - `CanMoveTo` / `MoveTo`：只能去连着的点，走到最后一列后 `IsLastColumn` 为真。

## 验收标准
- [ ] 编译无报错无警告；全部 EditMode 测试通过（包括新的）
- [ ] 生成场景 3 次后 `Assets/_MMF/Data/Tuning/RunTuning.asset` 存在，数值窗口里出现"路线"组，7 个数值都在，标签是中文
- [ ] 改过 `RunTuning.asset` 里的值后再生成场景，值不会被改回默认

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Data/RunTuning.cs` | 新增 | 路线组数值 |
| `Assets/_MMF/Scripts/Run/RouteMap.cs` | 新增 | 路线图模型 + 生成 + 走图 |
| `Assets/_MMF/Tests/EditMode/RouteMapTests.cs` | 新增 | 测试 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只加 `LoadRunTuning()` 和一处调用；其他不动 |

`.meta` 由 Unity 生成，不要手写 GUID（`Run` 文件夹的 `.meta` 也一样）。

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`ProjectSettings/`、`Packages/`、`Assets/_MMF/Data/Tuning/*.asset`（`RunTuning.asset` 由生成器创建）、`Assets/_MMF/Data/Resources/`
- **这次不做**：路线图画面（T024b）；打赢后打开路线图、进下一站、带东西走、"第 2/3 站"显示、通关画面、普通 / 难的数值真正生效（T024c）。`CustomerTuning` 的"净化几个顾客算赢"这次不动（T024c 再处理）。
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法

## 给用户的试玩步骤
这一步游戏里看不到变化。打开 `MMF → 数值`，能看到新的"路线"组。
