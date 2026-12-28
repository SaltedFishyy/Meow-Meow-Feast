## 完成情况
- ❌ 编译检查通过，三个程序集均无报错、无警告。生成器连续运行 3 次及场景引用检查尚未执行。
- ❌ 新增测试通过独立 Mono 验证，覆盖 20 个排点编号及再生规则。尚未运行完整 Unity EditMode 测试。
- ❌ 开局分布、30 次换点、独立计时、一次采光后全部再生均通过逻辑验证，尚未进行 Unity Play 实测。
- ✅ 删除车辆遮盖蘑菇的旧逻辑，保留防推机制。`Combat Prototype` 场景未改动。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Data/ForageTuning.cs` — 拆分蘑菇总数和点位数量，增加深度权重、每林最少点数，更换间距字段。删除旧间距字段和车辆距离常量。
- `Scripts/Cooking/MushroomPatches.cs` — 实现按面积分配、深度加权排点、开局分布及换点再生。
- `Scripts/Cooking/MushroomSpot.cs` — 保留扎根和采摘检测，删除车辆遮盖及原地再生逻辑。
- `Editor/SceneBuild/Prototype/PrototypeForage.cs` — 删除失效的序列化引用接线。
- `Tests/EditMode/MushroomPatchesTests.cs` — 增加 20 个编号的数量、间距、树丛净距及深度密度测试。
- `Tests/EditMode/MushroomSpotTests.cs` — 增加换点、空点、总数、独立计时和全部采光测试。

## 疑问（需要确认，没有就写"无"）
- 无。

## 决定 / 假设（仅限技术层面）
- 沿用 `_mushroomCount` 表示地图蘑菇总数，已确认现有资产保存值为 8。
- 使用小路中心线候选点和深度加权随机抽样，解决默认窄路难以随机命中的问题。
- 集中管理再生队列，每次采摘独立记录时间和来源点。
- 保留 `IsRooted`，因为 `TruckPush` 和 `ThicketItems` 仍依赖它。
- 保留生成器原有方法签名，避免修改清单外的调用文件。

## 用户需要在 Unity 里做的事
由 Claude 按原计划执行：

1. 连续运行 3 次 `MMF → Build Prototype Scene`，检查保存及序列化引用。
2. 运行完整 EditMode 测试。
3. 进入 Play 验证实际采摘和再生表现。

## 已知问题 / 未完成
- Unity 编辑器内的生成器、完整测试和 Play 验收尚未执行。
- 未修改任何场景、数值资产、换行符或 BOM。已有的其他资产改动保持原状。
- `git diff --check` 通过。