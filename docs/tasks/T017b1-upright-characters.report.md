## 完成情况
- ❌ 编译与测试：运行时、编辑器、EditMode 测试程序集均已独立编译通过，无报错、无警告。尚未完成 Unity 内三次场景生成和测试运行。
- ✅ 角色立起：玩家、团子、顾客面向镜头，图片底边对齐脚下位置，保留原有物理组件。
- ✅ 脚下影子：已实现半透明椭圆影子，随角色移动和消失。
- ✅ 前后遮挡：已实现按脚底世界坐标 Y 排序。
- ✅ 状态显示：保留闪白、闪橙、净化变白、倒地压扁变灰及头顶图标和文字。
- ✅ 镜头俯角：每帧跟随镜头旋转，支持运行时调整至 90°。

以上显示功能已完成代码实现，尚待 Play 实测。

## 改动文件
- `Assets/_MMF/Scripts/Core/UprightVisual.cs` — 新增角色朝向和脚底对齐组件。
- `Assets/_MMF/Scripts/Combat/Monster.cs` — 改为缓存子物体渲染器，删除根物体的 SpriteRenderer 强制依赖。
- `Assets/_MMF/Scripts/Combat/MonsterAttack.cs` — 改为缓存子物体渲染器。
- `Assets/_MMF/Scripts/Combat/Customer.cs` — 改为缓存子物体渲染器。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 创建角色显示层、影子、圆形贴图，配置头顶显示和透明排序。

## 疑问
无。

## 决定 / 假设
- 使用 `SortingGroup`，以脚底作为角色排序基准。
- 在 `Awake` 缓存镜头和渲染器引用，在镜头更新后执行角色朝向更新。
- 头顶显示共用角色视觉中心节点，沿用原有偏移，因此无需修改 `PlayerDownedView.cs`。
- 未修改玩法、Physics2D 或已有数值资产。

## 用户需要在 Unity 里做的事
1. 等待脚本编译完成，运行 **MMF → Build Prototype Scene**，连续生成三次。
2. 运行全部 EditMode 测试。
3. 按 Play，检查橙色玩家、紫色团子、粉色顾客是否立起并带有影子。
4. 绕团子走动，检查上方被遮挡、下方挡住团子的效果。
5. 检查受击、攻击预警、净化、倒地和头顶显示，再将镜头俯角调至 90° 验证。

## 已知问题 / 未完成
- 电脑操作工具未获准控制 Unity，因此未能执行场景生成、EditMode 测试及 Play 验收。
- `WhiteCircle.png`、`Renderer2D.asset` 和 `Prototype.unity` 将在运行生成器时创建或更新。
- 已通过 `git diff --check`，保留了工作区原有的数值资产改动。