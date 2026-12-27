## 完成情况
- ✅ 已完成餐桌布局、最近空座位选择、丧尸跨桌及数值标签修改。
- ✅ Runtime、Editor、EditMode 测试程序集编译通过，零报错、零警告。
- ❌ 生成器连续运行 3 次及序列化引用验证，尚未在 Unity 中执行。
- ❌ EditMode 测试已更新并编译通过，尚未实际运行。
- ❌ 四人入座、第五人放下及多方向入座，待 Play 验证。
- ❌ 玩家通行、绕桌及桌子阻挡，待 Play 验证。
- ❌ 丧尸跨桌攻击及追出车，待 Play 验证。
- ❌ 扔煎肉喂食逻辑保持原样，待 Play 验证。

## 改动文件
- `Scripts/Truck/TruckSeats.cs` — 删除旧布局，新增餐桌布局、整套边缘距离判断及最近空座位选择。
- `Scripts/Data/CarryTuning.cs` — 仅修改指定的两处标签。
- `Scripts/Combat/TurnedZombies.cs` — 永久忽略餐桌和座位碰撞，保留玩家碰撞恢复逻辑。
- `Editor/SceneBuild/Prototype/PrototypeSeats.cs` — 新增浅棕色餐桌、实体碰撞体及序列化引用。
- `Tests/EditMode/TruckSeatsTests.cs` — 更新布局、通道、边缘距离及空座位测试。

## 疑问
- 无。

## 决定 / 假设（仅限技术层面）
- 由 `TruckSeats` 统一管理餐桌和座位的碰撞忽略。
- 使用 Unity 自带的 Roslyn 和现有编译参数进行独立编译检查。
- 未修改场景、数值资产或其他文件。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行生成器更新 `Prototype.unity`。
2. 打开场景按 Play，打晕顾客，扛到餐桌旁按 E 入座。
3. 分别从上下两头和左侧尝试入座，检查满座、玩家通行、丧尸追击及扔肉喂食。

## 已知问题 / 未完成
- 尚未执行 Unity 场景生成、EditMode 测试及 Play 验收。
- 未做 T033b 上菜和 T033c 挣脱绳子，符合本次范围。