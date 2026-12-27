## 完成情况
- ❌ 编译检查通过，Runtime、Editor、EditMode 测试程序集均无报错无警告。尚未运行生成器 3 次及验证序列化引用。
- ❌ EditMode 测试已编译，尚未实际运行。
- ❌ 餐桌和 4 个座位已接入立式卡片、桌腿和阴影，待 Play 验证。
- ❌ 已复用家具后沿排序机制，顾客及头顶条的遮挡关系待 Play 验证。
- ❌ 玩家、丧尸与家具的遮挡关系待 Play 验证。
- ❌ 菜和进度条已改为从 `Surface` 定位，待 Play 验证。
- ✅ 代码核对确认餐桌碰撞为 1×2.5、座位为 1×1，位置、绑人和上菜范围逻辑未改。

## 改动文件
- `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypeFurniture.cs` — 增加可选的双桌腿绘制，保留锅台原有绘制逻辑。
- `Assets/_MMF/Editor/SceneBuild/Prototype/PrototypeSeats.cs` — 删除桌椅根物体的旧精灵创建逻辑，复用家具卡片并连接桌面引用。
- `Assets/_MMF/Scripts/Truck/TruckSeats.cs` — 桌子根缩放保持 1，直接设置碰撞体尺寸。
- `Assets/_MMF/Scripts/UI/DiningTableView.cs` — 菜和进度条跟随桌面中心。

## 疑问
无。

## 决定 / 假设
- 餐桌卡片直接读取布局刷新后的碰撞体尺寸，避免重复定义占地。
- `DiningTableView` 执行顺序调整为 101，确保在 `FurnitureVisual` 更新朝向后定位。
- 使用 Unity 已生成的编译参数进行独立编译检查，未启动 Unity batchmode。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行场景生成器，更新场景和占位图，并完成连续生成 3 次及 EditMode 测试。
2. 打开 `Prototype.unity`，按 Play 进车，检查右侧餐桌和座位。
3. 绑一个顾客、上一份菜，检查顾客、桌面菜品、进度条及前后遮挡。

## 已知问题 / 未完成
- Unity 场景生成、实际测试及 Play 视觉验收尚未完成。
- 已通过 `git diff --check`，保留原有 LF 换行。仅修改指定四个脚本，未修改场景、图片、数值资产或 `LocalPackages/`。