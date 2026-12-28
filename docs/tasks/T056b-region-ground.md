# T056b — 自己画地图 ②：不规则的地面，区域外全是泥土地

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"大地图和开车"。上一步见 `docs/tasks/T056a-region-shapes.md`。

## 目标
把 `WorldLayout` 里的形状真正用到游戏里：地面按形状画，动物、顾客按形状走，路没有了。

## 要做的事
1. **`WorldZones` 改用形状**
   - 从 `WorldLayout` 读区域，`Forests` / `Grasslands` 改成 `IReadOnlyList<RegionShape>`。形状不能用的区域跳过，Console 一条警告写明第几块。
   - 坐标相对地图中心，**不再跟着地图大小拉伸**。伸出地图的部分不算：取点、判断都限制在地图里。
   - 森林和草原叠在一起时算森林。提供"这个点在不在草原"（在森林里就不算）。
   - 去掉 `Roads`、`IsOnRoad`、旧的矩形子物体和拉伸。`PickByArea` 改成按形状面积。
   - `Play` 时布局文件被改了（以后编辑器会改），不要求立刻生效。
2. **地面**：底色整张是泥土色（现在路的颜色 165, 112, 72）。每块区域用 `RegionShape` 的三角形画成一块地面，颜色照现在（森林 53, 103, 89；草原 155, 174, 96），森林盖在草原上面。编辑器里不 Play 也要看得到；网格运行时生成，不存进场景文件。伸出地图的部分不能露出来（裁掉或盖住都行，说明用了哪种）。
3. **动物、顾客**：出生点和闲逛的目的地都在自己那块形状里面（不是外框）。凹进去的形状，尽量选中间直线不穿出去的目的地，试过固定次数还没有就随便选一个在里面的。逃跑的动物照旧不离开草原。原来绕车的规则照旧。
4. **顾客出生的"边上"**（原来是路边或区域边）：有自己区域的 = 在区域里、离边 4 格 🟡以内；到处走的 = 在泥土地上，或者在某块区域里离边 4 格以内。其他规则（70%、离车、离镜头、间距）不变。`CustomerWorldTuning` 的显示名改成"出现在区域边上或泥土地的几率"。
5. **开车**：车中心在草原里就慢，其他地方正常速度。倍数沿用 0.5，字段改名成草原的意思并保留已有数值（`FormerlySerializedAs`），显示名"草原里车速（正常的几倍）"。过边线时平滑变速、来回蹭边线不抖，和现在一样。
6. **临时**：树（`ForestTrees`）、蘑菇（`MushroomPatches`）、车被森林挡住，这一步先用形状的外框矩形 `Bounds`，保证能编译、能玩。分别在 T056c、T056d、T056e 改。

**不做**：按形状摆树和蘑菇、车撞树、草丛装饰、场景窗口编辑。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；`WorldLayout.asset` 和已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增 / 改写测试：叠在一起算森林、伸出地图不算、地图变大时形状不动、按面积选区域、边上的判断（有区域的、到处走的）、草原变慢和蹭边线
- [ ] Play：地面是弯弯曲曲的 7 块，其他全是泥土；动物不出草原；兔族在森林、猫族在草原；每帧没有新的内存分配
- [ ] 没有用不到的旧代码（路、矩形地面、拉伸）；`Combat Prototype` 场景没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Core/WorldZones.cs` | 修改 | 第 1 条 |
| `Scripts/Core/RegionGround.cs` | 新增 | 第 2 条，只管画地面 |
| `Scripts/Combat/CustomerWander.cs`、`CustomerSpawner.cs`、`AnimalSpawner.cs`、`AnimalRoaming.cs`、`Monster.cs` | 修改 | 只改取点、范围、边上的判断 |
| `Scripts/Truck/TruckDrive.cs`、`Scripts/Data/DriveTuning.cs`、`Scripts/Data/CustomerWorldTuning.cs` | 修改 | 第 4、5 条 |
| `Scripts/Core/ForestTrees.cs`、`Scripts/Cooking/MushroomPatches.cs` | 修改 | 只在读取森林的那一处换成 `Bounds` |
| `Editor/SceneBuild/Prototype/PrototypeWorld.cs` | 修改 | 只改创建地面和区域 |
| `Tests/EditMode/` 里因此编不过或过时的测试 | 修改 | |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`、`ProjectSettings/`；其他序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
