## 完成情况

- ❌ 编译与生成器验收部分完成。Runtime、Editor、EditMode 三个程序集编译零报错、零警告。尚未连续运行生成器 3 次。
- ❌ 已改写区域重叠、地图裁剪、缩放、面积抽选、顾客边缘、草原减速及蹭边线测试。独立 Mono 环境下 18 个相关测试和 28 组裁剪检查通过，完整 Unity EditMode 测试待运行。
- ❌ 已实现不规则地面、泥土底色、动物与顾客的形状范围限制。尚未进行 Play 试玩和 Profiler 每帧分配检查。
- ✅ 已删除旧道路、矩形地面和布局拉伸逻辑。未修改 `Combat Prototype` 场景。

## 改动文件

以下路径均相对 `Assets/_MMF/`。

- `Scripts/Core/WorldZones.cs` — 读取形状、处理森林优先级、地图裁剪及面积抽选，删除旧道路和拉伸逻辑。
- `Scripts/Core/RegionGround.cs` — 新增编辑器及运行时临时地面网格。
- `Scripts/Combat/CustomerWander.cs`、`CustomerSpawner.cs` — 形状取点、直线路径检查、区域边缘及泥土地判断。
- `Scripts/Combat/AnimalSpawner.cs`、`AnimalRoaming.cs`、`Monster.cs` — 限制动物出生、逃跑和实际移动范围。
- `Scripts/Truck/TruckDrive.cs` — 草原减速、边界防抖、森林外框阻挡。
- `Scripts/Data/DriveTuning.cs`、`CustomerWorldTuning.cs` — 更新显示名，保留旧车速倍数的序列化迁移。
- `Scripts/Core/ForestTrees.cs`、`Scripts/Cooking/MushroomPatches.cs` — 临时使用森林 `Bounds`。
- `Editor/SceneBuild/Prototype/PrototypeWorld.cs` — 接入地图资产和地面组件，删除矩形区域生成逻辑。
- `Tests/EditMode/WorldZonesTests.cs`、`CustomerDistributionTests.cs`、`TruckDriveTests.cs` — 删除过时道路测试，更新相关验收测试。

## 疑问

无。

## 决定 / 假设

- 对每个三角形分别进行地图边界裁剪，按裁剪后的面积抽选区域。
- 临时网格使用 `HideAndDontSave`，场景重新加载时重建。
- 沿用原有 32 次取点上限及车速边界防抖容差。
- 未手改场景、地图资产和数值资产，保留原有文件换行格式。

## 用户需要在 Unity 里做的事

由 Claude 按任务约定执行：

1. 连续运行 `MMF/Build Prototype Scene` 3 次，检查保存、序列化引用和已有资产保留情况。
2. 运行完整 EditMode 测试，核对已知的 3 个队友叉子测试。
3. Play 检查七块地面、动物与顾客范围、草原车速及 Profiler GC Alloc。

## 已知问题 / 未完成

- Unity 编辑器内的上述验收尚未执行。
- 树、蘑菇和车辆森林阻挡仍按任务要求使用外框矩形，留待 T056c、T056d、T056e。