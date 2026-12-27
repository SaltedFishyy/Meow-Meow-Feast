## 完成情况
- ✅ 运行时、Editor、EditMode 测试程序集编译通过，零报错、零警告。
- ✅ 实现离车身 15～20 格、画面外分散出生，检查地图边界、玩家距离、竖起的身体和障碍物。
- ✅ 开车时允许向外搜索，找不到位置则下一帧重试，保留原有波次计时、数量上限和提示。
- ✅ 新增独立接近速度，默认 1.5，实时读取。追玩家和到达车边后恢复原速度，顾客变成的丧尸不受影响。
- ✅ 新增取点测试。独立运行 4,608 次取点及阻塞重试检查，全部通过。
- ❌ 尚未运行完整 Unity EditMode、生成器三次及 Play 验收。
- ✅ `Combat Prototype` 场景未改动，未修改任何场景或数值资产。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Data/WaveTuning.cs` — 新增出生距离和接近速度。
- `Scripts/Combat/ZombieWaves.cs` — 实现新出生规则和重试机制；删除 `EdgePoint`。
- `Scripts/Combat/Monster.cs` — 接入波次专属速度。
- `Scripts/Combat/MonsterTargeting.cs` — 判断是否到达车边。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 接入餐车和摄像机引用。
- `Tests/EditMode/ZombieWavesTests.cs` — 删除旧地图边缘测试，新增出生规则测试。

## 疑问
- 无。

## 决定 / 假设
- 出生距离以车身矩形最近点计算，可调下限，区间宽度保持 5 格。
- 使用已有墙边避让距离和攻击范围判断到达车边。
- 待生成丧尸预留场上名额，避免重试期间突破上限。
- 摄像机跟随更新后再检查出生位置。

## 用户需要在 Unity 里做的事
- 由 Claude 运行 `MMF/Build Prototype Scene` 三次，检查场景保存及序列化引用。
- 运行完整 EditMode 测试及 Play 验收。

## 已知问题 / 未完成
- 独立取点验证使用模拟视野和障碍判定，实际 Unity 摄像机、物理碰撞、绕树攻击及实时调速仍需 Play 验证。
- 工作区原有的六个 `.asset` 修改均已保留。