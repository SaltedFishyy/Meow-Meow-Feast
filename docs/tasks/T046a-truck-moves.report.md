## 完成情况
- ✅ **编译** — 使用 Unity 生成的编译参数检查了 Runtime、Editor、EditMode 测试程序集，均无报错、无警告。
- ❌ **生成器连续运行 3 次** — 已完成组件挂载和引用接线，尚未在 Unity 中实际运行生成器。
- ❌ **EditMode 测试** — 已新增车速、起步、刹车、贴边滑、障碍阻挡、车内外判断和连续行驶 10 秒的位置误差测试，尚未实际运行。
- ❌ **Play 验收** — 已实现跟车逻辑，尚未实测位置误差、画面抖动及烹饪、吃饭、恶化计时。
- ❌ **Combat Prototype** — 未修改该场景及其生成器，尚未进行运行时回归验证。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

| 文件 | 改动 |
|---|---|
| `Scripts/Data/DriveTuning.cs` | 新增开车数值组，默认值为 8、0.4、0.3 |
| `Scripts/Truck/TruckDrive.cs` | 新增方向接口、加减速、地图边界和固定障碍检测 |
| `Scripts/Truck/TruckRiders.cs` | 新增动态物体跟车及刚体插值管理 |
| `Tests/EditMode/TruckDriveTests.cs` | 新增驾驶测试 |
| `Editor/PrototypeSceneBuilder.cs` | 挂载组件、连接引用、将两个锅台挂到餐车下 |
| `Scripts/Player/PlayerInteractor.cs` | 以餐车局部坐标记录锅台原位，放下时接回餐车 |
| `Scripts/Player/ThrownItem.cs` | 登记飞行中的物品，供跟车逻辑使用 |
| `Scripts/Combat/MonsterSkillTarget.cs` | 同步怪物受技能位移时缓存的起终点及插值状态 |
| `Scripts/Combat/MonsterTruckRoutine.cs` | 修正绕车游荡目标在餐车移动后留在原地的问题 |
| `Scripts/Combat/WorkshopWeaponController.cs` | 同步车内武器弹体的世界坐标 |

## 疑问（需要确认，没有就写"无"）
- 无。

## 决定 / 假设（仅限技术层面）
- 固定障碍采用 `LayerMask`，默认空掩码，供 T047 接入树木。
- 车内刚体随车移动期间临时关闭插值，停车或离车后恢复原设置。
- 武器库的弹体位置 setter 为内部访问权限，使用缓存委托更新位置，未修改 `LocalPackages/`。
- 已检查车内镜头、复活位置、投掷墙、上菜和绑人距离，这些逻辑已有动态坐标读取，无需修改。

## 用户需要在 Unity 里做的事
- 由 Claude 连续运行 3 次原型场景生成器，检查场景保存和序列化引用。
- 运行 EditMode 测试及 Play 验收。当前任务没有接入驾驶按键，需要通过 `SetDirection(Vector2)` 驱动车辆。

## 已知问题 / 未完成
- Unity 实机验收仍待完成，尤其是高刷新率下的抖动、物理碰撞和 GC 分配。
- 未手改场景、数值资产、项目设置或现有 `.meta` 文件。
- 未接驾驶座、按键及车外推开逻辑，符合本任务范围。
- `git diff --check` 已通过，未提交 Git。