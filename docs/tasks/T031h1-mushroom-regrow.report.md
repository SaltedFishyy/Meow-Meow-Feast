## 完成情况

- ❌ 编译检查通过，0 报错、0 警告。尚未在 Unity 中连续运行生成器 3 次。
- ❌ 新增的 3 个计时测试独立运行全部通过，尚未运行完整 EditMode 测试。
- ✅ 已实现原位置 4 个蘑菇、永久保留、摘掉后 30 秒原地再生，支持 Play 中实时调节。
- ✅ 背包满时蘑菇保留，不开始计时。
- ✅ 普通掉落物的过期和拾取逻辑保持不变。

以上玩法已完成代码检查，仍需 Play 实测。

## 改动文件

以下路径均位于 `Assets/_MMF/`。

- `Scripts/Data/ForageTuning.cs` — 新增野外食材数值组，默认再生时间 30 秒。
- `Scripts/Cooking/MushroomSpot.cs` — 新增蘑菇生成和再生逻辑。
- `Editor/SceneBuild/Prototype/PrototypeForage.cs` — 新增四个蘑菇点的生成及引用配置。
- `Editor/SceneBuild/Prototype/PrototypeHud.cs` — 删除原有摆放蘑菇的代码及对应无用引用。
- `Editor/PrototypeSceneBuilder.cs` — 增加一处生成调用。
- `Tests/EditMode/MushroomSpotTests.cs` — 新增 3 个计时测试。

## 疑问

无。

## 决定 / 假设

- 已确认数值组编号 17 未被占用。
- 使用 `LateUpdate` 检测成功拾取，记录拾取时间，每帧读取最新再生数值。
- `Combat Prototype.unity` 仍有 4 个 `WorldItem` 使用原序列化字段，因此保留该脚本全部现有逻辑。

## 用户需要在 Unity 里做的事

1. 由 Claude 运行生成器更新 `Prototype.unity`。
2. 打开场景，按 Play，捡一个蘑菇，30 秒后回到原地确认再生。
3. 验证未摘的蘑菇放置 70 秒仍在，以及背包满时不会重复生成。

## 已知问题 / 未完成

- 尚未执行 Unity 场景生成、完整 EditMode 测试和 Play 验收。
- 未修改场景、已有数值资产或 `LocalPackages/`。
- 动物和丧尸掉落留给 h2。