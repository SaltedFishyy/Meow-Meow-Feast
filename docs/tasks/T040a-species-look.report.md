## 完成情况
- ✅ 使用 Unity 自带编译器检查 Runtime、Editor、EditMode 三个程序集，均无报错、无警告。
- ✅ 实现猫族、兔族及按比重随机生成，支持全零和空列表。
- ✅ 实现占位图生成、独立底色、闪白还原、治愈变亮及进度条上移。
- ✅ 新增 1:1、3:0、全零、空列表四种 EditMode 测试。
- ✅ 保留原有碰撞、移动、座位绑定和丧尸生成逻辑。
- ❌ 生成器连续运行三次、EditMode 全量测试及 Play 实机验收尚未执行。

## 改动文件
均位于 `Assets/_MMF/` 下。

- `Scripts/Data/SpeciesDefinition.cs` — 新增种族定义及权重抽取。
- `Scripts/Combat/CustomerSpawner.cs` — 出生时随机分配种族。
- `Scripts/Combat/Customer.cs` — 保存种族、切换外观及治愈底色。
- `Scripts/Combat/Monster.cs` — 支持独立底色及闪白还原。
- `Editor/SceneBuild/Prototype/PrototypeSpecies.cs` — 新增种族资产及占位图生成器。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 接入种族列表并上移进度条。
- `Tests/EditMode/SpeciesDefinitionTests.cs` — 新增权重抽取测试。

## 疑问
无。

## 决定 / 假设
- 使用可选底色覆盖，其他怪物继续读取原定义颜色。
- 猫耳高 19 像素，兔耳高 35 像素，脸部均为 64×64 像素，枢轴位于脸中心。
- 保留原有晕倒染灰及压扁效果，通过耳形和五官区分种族。
- 已有种族资产直接复用，不覆盖设计师数值。

## 用户需要在 Unity 里做的事
按约定由 Claude 执行：
1. 连续运行三次原型场景生成器，检查场景保存和序列化引用。
2. 运行 EditMode 测试。
3. 进入 Play 验收两族外观及各状态表现。

## 已知问题 / 未完成
- 尚未进行 Unity 实机验证，不能确认运行时视觉效果及测试通过情况。
- 仅修改指定七个脚本，未手改场景、图片、资产或 `.meta`，未改动已有数值。