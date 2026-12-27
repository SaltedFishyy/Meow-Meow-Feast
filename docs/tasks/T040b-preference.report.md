## 完成情况
- ✅ 已实现种族偏好，猫喜欢肉，兔喜欢菌，命中任意喜欢的标签即生效。
- ✅ 喜欢的菜停住时间和进度均乘 1.5，保留连续小食减半规则。
- ✅ 已添加 `FavoriteEaten` 事件，治愈前触发，喂食失败时不触发。
- ✅ Runtime、Editor、EditMode 三个程序集通过 Roslyn 编译，零错误、零警告。
- ✅ 新增 13 个测试用例，覆盖指定菜品、连续减半、事件次数及无种族情况。
- ✅ 已按现有数值窗口机制添加种族偏好和顾客效果倍数。
- ❌ 尚未在 Unity 中执行全部测试、连续三次生成场景及检查序列化引用。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Data/SpeciesDefinition.cs` — 添加喜欢的标签及判断方法。
- `Scripts/Data/CustomerTuning.cs` — 添加默认值为 1.5 的效果倍数。
- `Scripts/Combat/Customer.cs` — 应用偏好倍率，添加事件。
- `Editor/SceneBuild/Prototype/PrototypeSpecies.cs` — 仅在新建或标签为“无”时填入默认偏好。
- `Tests/EditMode/CustomerPreferenceTests.cs` — 新增偏好测试。

## 疑问（需要确认，没有就写"无"）
无。

## 决定 / 假设（仅限技术层面）
- 使用标签位运算判断偏好，命中多个标签仍只乘一次。
- 测试读取项目现有菜谱资产，初始进度设为 5，避免 +90 被治愈上限截断。
- 保留原有文件换行格式，未修改场景、资产或图片。

## 用户需要在 Unity 里做的事
- 由 Claude 连续运行三次场景生成器，检查场景保存及序列化引用。
- 运行全部 EditMode 测试，核对已知三个队友叉子测试之外的结果。
- 打开 `MMF → 数值`，确认两个新增字段正常显示。

## 已知问题 / 未完成
Unity 编辑器内验收尚未执行。静态编译及 `git diff --check` 均已通过。