## 完成情况
- ✅ `FryingStation` 改名为 `CookStation`，已验证 `.meta` 文件内容及 GUID 完全不变。
- ✅ 实现最近可达料理台查询，复用原有距离算法。
- ✅ 举起、放下、倒地掉落及放置预览均使用实际举起的料理台。
- ✅ 移除两个玩家组件的 `_station` 序列化引用，保留桌边焦土显示“x”的逻辑。
- ✅ Runtime、Editor、EditMode 测试程序集独立编译通过，零报错、零警告。
- ❌ 生成器连续运行 3 次及序列化引用检查尚未执行。
- ❌ 已新增 5 个 EditMode 测试，尚未在 Unity 中运行。
- ❌ Play 模式玩法回归尚未执行。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Cooking/FryingStation.cs` → `CookStation.cs`（含 `.meta`）— 改名、登记管理、距离查询及焦土判断。
- `Scripts/Player/PlayerInteractor.cs` — 动态选择并记录举起的料理台。
- `Scripts/Player/PlayerServe.cs` — 改用静态查询。
- `Scripts/Cooking/PanCooking.cs`、`Scripts/UI/PanCookingView.cs` — 仅替换类型名。
- `Editor/SceneBuild/Prototype/PrototypeCooking.cs`、`PrototypeSeats.cs` — 更新类型，删除失效引用赋值。
- `Tests/EditMode/CookStationTests.cs` — 新增 5 个测试。

## 疑问

无。

## 决定 / 假设（仅限技术层面）

- 最近距离按碰撞盒边缘计算，与原 `InRange` 一致。
- 焦土优先按料理台配置的物品引用判断。场上没有启用的料理台时，使用现有物品 ID `Burnt` 判断。
- 保留 `"FryingStation"` 贴图资源名称，避免破坏资源加载。

## 用户需要在 Unity 里做的事

由 Claude 按计划运行 `MMF/Build Prototype Scene` 连续 3 次，检查场景引用，再运行 EditMode 测试及 Play 回归。

## 已知问题 / 未完成

- 尚未完成 Unity 实际运行验收。独立编译通过不能替代运行验证。
- 未修改场景、`.asset`、`LocalPackages/`，未执行 Git 提交。