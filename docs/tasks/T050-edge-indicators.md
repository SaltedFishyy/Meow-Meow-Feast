# T050 — 屏幕边上提示附近的顾客

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"大地图和开车 / 屏幕边提示"。

## 目标
离车 30 格以内、但不在画面里的顾客，屏幕边上有一个小图标指向他。

## 要做的事
1. **`Scripts/Data/IndicatorTuning.cs`**（`TuningGroup("屏幕边提示", 28)`）：离餐车几格以内会提示 30、图标大小（像素）44 🟡，Play 时改立刻生效。
2. **`Scripts/UI/CustomerIndicators.cs`**：
   - 对象：走动的、晕倒在地上的顾客。被扛着的、坐在车上的、治愈的、变成丧尸的不提示。
   - 用 `CameraView.Contains` 判断在不在画面里；露出来一点就不提示。
   - 图标：这个顾客种族的脸（现成的种族图片），外面一个小圆底，旁边一个小箭头指向他的方向。没见过的也一样显示 🟡。
   - 位置：从画面中心朝他的方向，落在屏幕边内侧；要让开左上角的血、顶部中间的餐车血条和计数、左下角的背包栏，不盖住也不被盖住。两个顾客方向接近时，图标沿边错开，不叠在一起。
   - 移动平滑，不闪、不跳；不挡鼠标点击（`raycastTarget` 关掉）。
   - 开车、走路、车里都显示；完成 / 失败的画面出现时藏起来。
   - 图标用对象池，不在每帧 `FindObjectsByType`，不产生 GC。
3. 位置算法写成纯静态方法，方便测试。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：八个方向的位置都在边内侧并让开三块 HUD；半径边界；方向接近时错开
- [ ] Play：画面外 30 格内的顾客各有一个图标，方向对；走进画面图标消失；超过 30 格没有；16:9 和 4:3 都不出界、不盖住 HUD
- [ ] `Combat Prototype` 场景没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/IndicatorTuning.cs`、`Scripts/UI/CustomerIndicators.cs` | 新增 | |
| `Editor/SceneBuild/Prototype/PrototypeIndicators.cs`、`Tests/EditMode/CustomerIndicatorsTests.cs` | 新增 | 生成器部分、测试 |
| `Scripts/Combat/Customer.cs`（或 `CustomerSpawner.cs`） | 修改 | 只提供现有顾客的只读列表 |
| `Editor/PrototypeSceneBuilder.cs` | 修改 | 只接上 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`、`ProjectSettings/`；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
