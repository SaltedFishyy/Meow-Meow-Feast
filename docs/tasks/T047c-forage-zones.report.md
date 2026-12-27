## 完成情况
- ✅ Runtime、Editor、EditMode 测试程序集编译通过，零报错、零警告。
- ✅ 蘑菇改为 Play 开始时在森林生成，默认 8 个。编号 1～50 的独立测试均摆满，满足间距、分布及可重复性要求。
- ✅ 动物默认数量改为 6，出生、游荡、逃跑共用草原范围，支持按个体设置活动范围。
- ✅ 小森林摆放、逃跑范围及现有 AnimalRoaming 测试通过独立验证。
- ❌ 尚未在 Unity 中执行生成器连续三次、完整 EditMode 测试及三分钟 Play 验收。
- ✅ `Combat Prototype` 场景未修改，未修改任何 `.asset`。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Cooking/MushroomPatches.cs` — 新增森林蘑菇布局及运行时生成。
- `Scripts/Data/ForageTuning.cs` — 新增三个蘑菇数值，动物默认数量改为 6。
- `Scripts/Combat/CustomerWander.cs` — 增加可按个体设置的活动范围及绕车范围限制。
- `Scripts/Combat/AnimalRoaming.cs` — 限制逃跑范围。
- `Scripts/Combat/AnimalSpawner.cs` — 动物出生及重生使用草原范围。
- `Editor/SceneBuild/Prototype/PrototypeForage.cs` — 删除旧固定蘑菇坐标，接入运行时生成器和动物范围。
- `Editor/SceneBuild/Prototype/PrototypeWorld.cs` — 返回环境及森林组件引用。
- `Editor/PrototypeSceneBuilder.cs` — 连接上述引用。
- `Tests/EditMode/MushroomPatchesTests.cs` — 新增布局、间距、小森林及逃跑范围测试。

## 疑问
- 无。

## 决定 / 假设
- 使用明确的脚本执行顺序，确保森林树干布局完成后再摆蘑菇。
- 使用独立的 `System.Random` 和有限次数采样，不影响 Unity 全局随机状态。
- 保留 `MushroomSpot` 原有代码，复用其采摘、再生和遮挡逻辑。
- 未设置活动范围的顾客继续使用整张地图。

## 用户需要在 Unity 里做的事
- 由 Claude 按计划更新现有数值资产，运行 `MMF/Build Prototype Scene` 三次，检查场景保存及序列化引用。
- 运行完整 EditMode 测试和 Play 验收。

## 已知问题 / 未完成
- 独立编译和纯逻辑验证已通过，但尚未完成 Unity 内的实际场景验证，尤其是动物被车推进森林后的返回行为、边缘逃跑及三分钟持续运行表现。
- 未启动 Unity batchmode，未手改场景或生成 `.meta`。