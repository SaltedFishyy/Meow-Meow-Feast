# T038b — 整理：鼠标拖放和锅画面拆出共用部分

> 给 Codex：先读 `AGENTS.md`，再读本说明书。这是**整理任务**（制作人已同意）：只改结构，**玩法必须和现在完全一样**，不加新功能。

## 目标
下一步加汤锅：拖食材进锅、拖回背包、画面出现 / 收起都和煎锅一样，只有"划一下翻面"换成"画圈搅拌"。先把煎锅里共用的部分拆成基类，汤锅就不用抄一遍。

## 要做的事
1. 新 `Scripts/UI/StationView.cs`（抽象基类）：从 `PanCookingView` 移出和"煎"无关的部分——画布、点击范围、锅的图、食物图、镜头、`IsVisible`、按 `IsVisible` 显示 / 收起、世界画面的位置和大小限制（`LateUpdate`）。`PanCookingView` 继承它，只留进度圈、翻面提示、翻面动画、冒烟。
   - `IsVisible` 改成：这个料理台**被这个玩家举着**，或者玩家没举着任何料理台、而它是 `CookStation.NearestInRange` 返回的那个。只有一个料理台时结果和现在一样；以后两个都够得着时只出现一个画面。
2. 新 `Scripts/UI/StationDragInput.cs`（抽象基类）：从 `PanDragInput` 移出共用部分——从背包格拖进锅、从锅拖回背包格、拖动图标、按 E 放选中的、取消、屏幕范围计算。留给子类的：锅里现在的东西、放入、拿回、以及"在锅上按下 / 移动 / 松开"的手势。`PanDragInput` 继承它，只留划一下翻面和煎好进背包。
3. `PlayerInputReader`：去掉序列化的 `_panDrag`，改成取玩家身上所有 `StationDragInput`。左键按下：依次问，第一个处理了就停。按 E 走到放食材那一步：只交给画面正显示着的那个；都没显示就什么都不发生（和现在一样）。取引用只取一次；没有任何拖放组件的场景（营地）不能报错。
4. **序列化字段名不许改**（移到基类后名字也照旧），队友的 `Combat Prototype` 场景里的引用不能断。`_pan` 留在子类。
5. 生成器跟着改：不再填 `_panDrag`；其余照旧。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] 煎锅所有操作和以前一样：拖进、满了放不进、太早划没反应、翻面、煎好进背包、背包满了留在锅里、拖回、按 E 放、焦、举着时画面还在
- [ ] `PanDragInput`、`PanCookingView` 里没有和基类重复的代码

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/UI/StationView.cs`、`Scripts/UI/StationDragInput.cs` | 新增 | |
| `Scripts/UI/PanCookingView.cs`、`Scripts/UI/PanDragInput.cs` | 修改 | 移出共用部分，不改剩下的逻辑 |
| `Scripts/Player/PlayerInputReader.cs` | 修改 | 只改第 3 条 |
| `Editor/SceneBuild/Prototype/PrototypeCooking.cs` | 修改 | 只改第 5 条 |

场景由 Claude 用生成器更新，不要手改。`.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：汤锅；任何玩法、界面或数值变化
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
