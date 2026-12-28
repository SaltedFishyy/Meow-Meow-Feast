## 完成情况
- ❌ Runtime、Editor、EditMode 三个程序集均编译通过，零报错、零警告。尚未在 Unity 中连续运行生成器 3 次并检查序列化引用。
- ❌ 已新增区域布局、道路边界、实时缩放、面积加权选择测试，尚未运行 EditMode 测试。
- ❌ 已实现新地图、顾客和动物分区、区域外返回逻辑，尚未进行 Play 验收。
- ✅ 已移除旧的地图对半分逻辑及临时数量不足警告，`Combat Prototype` 场景未改动。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Core/WorldZones.cs` — 三组只读矩形、实时缩放、道路判定和面积加权选择。
- `Scripts/Combat/CustomerWander.cs` — 固定所属区域，补充上下边界绕车和区域外返回处理。
- `Scripts/Combat/CustomerSpawner.cs` — 出生时按面积选择区域。
- `Scripts/Combat/AnimalSpawner.cs` — 出生及重生时选择草原。
- `Scripts/Core/ForestTrees.cs` — 分配树木到三块森林，删除数量不足警告。
- `Scripts/Cooking/MushroomPatches.cs` — 分配蘑菇到三块森林，删除数量不足警告。
- `Editor/SceneBuild/Prototype/PrototypeWorld.cs` — 新地图布局、地面颜色和排序。
- `Editor/SceneBuild/Prototype/PrototypeScent.cs` — 删除覆盖区域排序的旧逻辑。
- `Tests/EditMode/WorldZonesTests.cs` — 新增区域测试。

## 疑问
- 无。

## 决定 / 假设
- 道路边界沿用 Unity `Rect.Contains` 规则，包含最小边界，不包含最大边界。
- 树木和蘑菇总数暂时均分，余数按森林顺序分配。
- 使用区域索引保留个体归属，地图缩放后仍对应原来那块区域。

## 用户需要在 Unity 里做的事
1. 由 Claude 连续运行 3 次 `MMF/Build Prototype Scene`，检查保存和引用。
2. 运行 EditMode 测试。
3. 进入 Play，检查地图颜色、出生分布、区域外返回和实时缩放。

## 已知问题 / 未完成
- 尚未完成 Unity 内的实际验收。
- 未修改场景、数值资产或清单外文件，保留了工作区原有的资产改动。
- `git diff --check` 检查通过。