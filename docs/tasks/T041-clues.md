# T041 — 爱心和"已经知道"图标

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"线索"。

## 要做的事
1. 新 `Scripts/Run/SpeciesKnowledge.cs`：场景里一个，记住这一局哪些种族已经知道了。某一族的顾客第一次发出 `Customer.FavoriteEaten` 就记下，并发出事件。重开（重新载入场景）自然清空，**不要用静态变量存**。
2. 新 `Scripts/UI/CustomerClueView.cs`：挂在顾客模板上。
   - **爱心**：自己的 `FavoriteEaten` 发出时，头上冒一个红色爱心，显示"爱心显示几秒"（放 `CustomerTuning`，默认 1.5），稍微往上飘、最后淡出。显示中又吃到就重新计时。被这一口治好、正在变亮时也要看得到；顾客先消失的话跟着消失。
   - **已知图标**：这一族已经知道了，进度条**右边**一直显示小图标（肉或菌）；同族在场的马上都显示，后来出现的一出现就有。没知道的不显示。
   - 爱心、进度条、图标互相不挡，也不被餐车墙挡住（做法参考进度条往镜头方向移的处理）。
3. `SpeciesDefinition` 加"已经知道时的图标"（Sprite）。
4. 生成器：画 `Heart.png`、`MeatIcon.png`、`MushroomIcon.png` 占位图（缺了才画）。三个图标形状要明显不同，缩小了也认得出：肉 = 带骨头的肉，红褐色；菌 = 有伞盖和柄，米黄色。图标直接画成彩色，不用染。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：第一次才触发"知道了"、两族分开记、没有种族的不报错
- [ ] Play：开局谁头上都没有图标；猫族吃煎肉 → 冒爱心 1.5 秒，所有猫族出现肉图标，兔族没有；兔族吃煎肉没反应；新来的猫族一出现就有图标；重开后都没了
- [ ] Console 没有报错

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Run/SpeciesKnowledge.cs`、`Scripts/UI/CustomerClueView.cs`、`Tests/EditMode/SpeciesKnowledgeTests.cs`、`Editor/SceneBuild/Prototype/PrototypeClues.cs` | 新增 | |
| `Scripts/Data/SpeciesDefinition.cs`、`Scripts/Data/CustomerTuning.cs` | 修改 | 各加一个字段 |
| `Scripts/Combat/CustomerSpawner.cs` | 修改 | 最多加"有顾客出现"的通知 |
| `Editor/SceneBuild/Prototype/PrototypeSpecies.cs`、`Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 修改 | 只接上图标和新组件 |

场景和 `.asset`、图片由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`；已有的序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

