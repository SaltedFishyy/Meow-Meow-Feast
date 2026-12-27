# T038a — 整理：能和任何料理台互动

> 给 Codex：先读 `AGENTS.md`，再读本说明书。这是**整理任务**（制作人已同意）：只改结构，**玩法必须和现在完全一样**，不加新功能。

## 目标
后面要加汤锅台。现在 `PlayerInteractor`、`PlayerServe` 写死只认一个 `FryingStation`。改成能和场上任何料理台互动。

## 要做的事
1. `FryingStation` 改名 `CookStation`（它本来就只管位置、距离、内容标记、被举起，没有煎的规则）。脚本和 `.meta` 一起改名，**GUID 不变**，字段名不变，这样队友的 `Combat Prototype` 场景里的引用不断。用到它的地方跟着改类型名。
2. `CookStation` 启用时把自己登记进一个静态列表，停用时移除（做法参考 `WorldItem.ActiveItems`）。加一个静态方法：给玩家位置，返回**够得着的里面离得最近的**料理台，没有就返回 null。距离算法用现在 `InRange` 的，不要写两份。
3. `PlayerInteractor`：去掉序列化的 `_station`。空手时举起最近的那个；举着时记住举的是哪一个，放下、倒地掉落、放置预览都用它。场上没有料理台时不报错。
4. `PlayerServe`：去掉 `_station`，"站在料理台旁边"和"是不是焦土"改用上面的方法。没有够得着的料理台时，焦土在桌边按 E 仍然要显示"x"（和现在一样）。
5. 生成器跟着改，不再填已经去掉的引用。
6. 测试 `Tests/EditMode/CookStationTests.cs`：没有料理台 → null；一个够得着 / 够不着；两个都够得着选近的；停用的不算。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play 和以前一样：靠近出现锅画面、拖进去、翻面、煎好进背包、拖回、焦、举起 / 放下 / 放不下的红"x"、举着时倒地掉回、桌边按 E 的各种情况

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Cooking/FryingStation.cs`(+meta) → `CookStation.cs` | 改名 + 修改 | 第 1、2 条 |
| `Scripts/Player/PlayerInteractor.cs`、`Scripts/Player/PlayerServe.cs` | 修改 | 第 3、4 条 |
| `Scripts/Cooking/PanCooking.cs`、`Scripts/UI/PanCookingView.cs` | 修改 | 只改类型名 |
| `Editor/SceneBuild/Prototype/PrototypeCooking.cs`，以及生成器里填 `PlayerServe._station` 的那个文件 | 修改 | 只改第 5 条 |
| `Tests/EditMode/CookStationTests.cs` | 新增 | |

场景由 Claude 用生成器更新，不要手改。`.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：汤锅；拖放和锅画面的整理（T038b）；任何玩法或数值变化
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
