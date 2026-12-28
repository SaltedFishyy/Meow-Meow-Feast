## 完成情况
- ❌ Runtime、Editor、EditMode 三个程序集编译零报错、零警告。生成器连续运行 3 次及序列化引用检查待执行。
- ❌ 独立 Mono 验证通过默认地图 20 个编号、大森林、极小森林、窄森林、相邻及重叠森林检查，6 个绕路测试和蘑菇布局检查通过。完整 Unity EditMode 测试待执行。
- ❌ 已实现树挡车、贴边滑动、倒车及单棵树透明处理。尚未进行 Play 试玩。
- ✅ 删除旧矩形排树和切条算法，车辆改用 `Thickets` 碰撞。未修改 `Combat Prototype` 场景及任何 `.asset`。

## 改动文件

以下路径均相对 `Assets/_MMF/`。

- `Scripts/Core/ForestLayout.cs` — 新增确定性排树算法，全地图共用 80 个碰撞盒上限。
- `Scripts/Core/ForestTrees.cs` — 接入新算法，删除旧切条排法。
- `Scripts/Data/ForestTuning.cs` — 新增边缘宽度、零散间距、密度、单树碰撞大小和开局空地大小。
- `Scripts/Truck/TruckDrive.cs` — 改用实际树木碰撞盒挡车。
- `Scripts/Combat/TreeRoute.cs` — 优化绕路搜索和静态可见性缓存。
- `Editor/SceneBuild/Prototype/PrototypeWorld.cs` — 接入车辆的森林引用。
- `Tests/EditMode/ForestTreesTests.cs` — 重写布局、间距、覆盖率及连通性测试。
- `Tests/EditMode/MushroomPatchesTests.cs` — 适配新排树接口。
- `Tests/EditMode/TruckDriveTests.cs` — 改用实际碰撞盒测试四向阻挡、滑动和倒车。

## 疑问
- 如果森林窄到连一个 `0.8 × 0.6` 的碰撞盒都放不下，是否允许缩小单树碰撞盒？目前优先保证碰撞盒不越界，此类森林可能为空。

## 决定 / 假设
- 使用 `RegionShape.Contains(Rect)` 完整检查碰撞盒，所有森林共享间距检查。
- 密度默认值为 `1`，调高后树丛随深度增大得更快。新增数值均下次 Play 生效。
- 绕路采用最小堆和静态树角可见性缓存，车辆位置实时检查。

## 用户需要在 Unity 里做的事

由 Claude 按约定执行：

1. 连续运行 `MMF/Build Prototype Scene` 3 次，检查场景保存、引用和已有数值。
2. 运行完整 EditMode 测试，核对已知的 3 个队友叉子测试。
3. Play 检查四向开车、顾客和丧尸绕路、树木透明、物品滑出及 Profiler。

## 已知问题 / 未完成

独立 Mono 实测，80 个碰撞盒时：

| 查询场景 | 首轮最慢 | 重复查询最慢 |
|---|---:|---:|
| 前往车边 | 0.685 ms | 0.292 ms |
| 横穿全图 | 1.503 ms | 0.380 ms |

横穿全图的首次查询仍超过约 1 ms 的目标。Unity 实机帧率及 GC Alloc 尚未验证。