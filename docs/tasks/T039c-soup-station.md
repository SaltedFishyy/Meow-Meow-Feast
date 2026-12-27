# T039c — 汤锅台、锅画面、画圈搅拌

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"汤锅"。规则已经在 `SoupPotModel`（T039b），这次只接到场景里。

## 要做的事
1. **锅台**：车里多一个汤锅台，1×1，开局在车内**左下角**，挡路，能像煎锅台一样举起、放下（现有 `CookStation` 已支持）。
   - `CookStation` 加一个序列化的开局位置（左上 / 左下，默认左上）；`TruckArea` 加取左下格的方法，和 `TopLeftCell` 共用计算，不要抄一遍。
   - 样子用 `PrototypeFurniture` 生成占位卡片，颜色和煎锅台明显不同（蓝绿色系），一眼分得出。锅台上的内容标记显示现在能拿的东西。
2. 新 `Scripts/Cooking/SoupPot.cs`：持有 `SoupPotModel`，每帧推进，同步锅台标记，提供放 / 拿 / 搅拌力度（参考 `PanCooking`）。走远了照样在煮，这时力度是 0。
3. 新 `Scripts/UI/SoupPotView.cs`，继承 `StationView`（世界和右边面板两种，和煎锅一样由"锅画面在右边"切换）：
   - 圆锅 + 汤的底色；最多 3 个食材显示成小色块；一圈进度。
   - 在煮时显示提示"画圈搅拌"；搅的时候食材绕着锅心转，越快转得越快。
   - 煮好：食物图变成那道汤的颜色，显示**菜名**（例如"肉菇汤"）和"拖回背包"。
   - 快煮干：冒烟、闪红（和煎锅同样的感觉）；焦了显示焦土颜色。
   - 冒烟的代码和 `PanCookingView` 一样的话，移到 `StationView` 共用，不要抄。
4. 新 `Scripts/UI/SoupDragInput.cs`，继承 `StationDragInput`：
   - 拖进、拖回、按 E 放，都用现成的。
   - **搅拌**：在锅上按住左键移动，算鼠标绕**锅心**每秒转几圈 ÷ "每秒搅几圈算一直搅"，限制在 0～1，就是搅拌力度。顺时针逆时针都行；来回晃不算（先对有方向的转速做约 0.2 秒平滑，再取大小）；离锅心太近（锅半径 15% 以内）不算。松开、离开锅的画面、锅空了，力度回到 0。时间用 `Time.deltaTime`。
   - 搅拌时松手在锅上：什么都不发生。从食物上按下、松在背包格上 = 拿回。
5. **生成器**：新 `Editor/SceneBuild/Prototype/PrototypeSoup.cs` 创建锅台和两个画面、拖放组件；和 `PrototypeCooking` 相同的搭建步骤共用方法，不要整段抄。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：开局汤锅台在车内左下角，不挡车门、餐桌、座位；餐车长宽调大调小后仍在左下角
- [ ] 走近出现汤锅画面、走远收起；煎锅和汤锅都够得着时只出现最近的那个
- [ ] 拖 2 个蘑菇、不搅约 12 秒出蘑菇汤；拖肉 + 蘑菇、一直画圈约 4 秒出肉菇汤；拖回背包、上桌有效果
- [ ] 煮好 6 秒不拿变焦土，焦土上不了桌；第 4 样、熟的放不进显示"x"
- [ ] 能举起来搬，举着时照样煮；煎锅的所有操作和以前一样
- [ ] Console 没有报错

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Cooking/SoupPot.cs`、`Scripts/UI/SoupPotView.cs`、`Scripts/UI/SoupDragInput.cs`、`Editor/SceneBuild/Prototype/PrototypeSoup.cs` | 新增 | |
| `Scripts/Cooking/CookStation.cs`、`Scripts/Truck/TruckArea.cs` | 修改 | 只加开局位置 |
| `Scripts/UI/StationView.cs`、`Scripts/UI/PanCookingView.cs` | 修改 | 只移冒烟的共用部分 |
| `Scripts/UI/StationDragInput.cs` | 修改 | 最多加搅拌需要的结束通知 |
| `Editor/SceneBuild/Prototype/PrototypeCooking.cs`、`Editor/PrototypeSceneBuilder.cs` | 修改 | 只拆共用搭建方法、调用新的生成步骤 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。已有的序列化字段名不许改（队友的场景在用）。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：种族和偏好、爱心；声音；改煎锅玩法
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play，走到车内左下角的汤锅，拖 1 块肉 + 1 个蘑菇进去，按住鼠标画圈，煮好拖回背包，到桌边按 E 上菜。
