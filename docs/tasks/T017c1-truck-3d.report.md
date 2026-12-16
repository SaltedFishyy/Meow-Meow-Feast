## 完成情况

- ❌ 编译与测试：Runtime、Editor、EditMode 三个 C# 程序集编译通过，零错误、零警告。尚未执行场景生成 3 次和 EditMode 测试。
- ✅ 立体车厢：已实现六段立体墙、浅色车顶及不同面的明暗区分。
- ❌ 前后遮挡：已实现不透明材质深度写入，待 Unity 实机验证。
- ✅ 进出车淡化：已实现前墙和车顶渐变，透明时关闭深度写入。
- ✅ 碰撞与门：保留原有碰撞体、门及怪物目标逻辑。
- ✅ 尺寸联动：车厢跟随原有布局，墙高下次 Play 生效。
- ✅ 数值配置：餐车组新增三个指定数值，默认值均符合说明书。

## 改动文件

- `Assets/_MMF/Scripts/Truck/TruckVisual.cs` — 新增立体车厢及淡化逻辑。
- `Assets/_MMF/Art/TruckUnlit.shader` — 新增分面着色及深度控制。
- `Assets/_MMF/Scripts/Truck/TruckArea.cs` — 增加地板和墙段的只读访问接口。
- `Assets/_MMF/Scripts/Data/TruckTuning.cs` — 新增三个数值。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 仅修改 `CreateTruck`，移除墙面平铺图片，配置立体显示组件。

## 疑问（需要确认，没有就写"无"）

无。

## 决定 / 假设（仅限技术层面）

- 使用 Unity 内置立方体网格和自定义 Unlit Shader，根据面法线区分明暗。
- 车顶厚度采用视觉常量 0.06。
- 淡化时间和透明度支持 Play 时实时调整。
- 保留已有 `TruckTuning.asset` 和其他数值资产的修改。

## 用户需要在 Unity 里做的事

1. 等待 Unity 导入新脚本和 Shader。
2. **运行 `MMF → Build Prototype Scene`**，重新生成场景。
3. 按 Play，绕车检查立体效果、遮挡和进出车淡化。
4. 打开 `MMF → 数值 → 餐车`，检查三个新增数值。

## 已知问题 / 未完成

Unity 窗口控制未获批准，因此 `Prototype.unity` 尚未重新生成，Shader 编译、连续三次场景生成、EditMode 测试及实际画面均未验证。

未修改玩法、Physics2D、渲染器配置或现有数值资产。