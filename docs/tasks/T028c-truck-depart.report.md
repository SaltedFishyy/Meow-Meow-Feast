## 完成情况
- ❌ Unity 自带编译器检查通过，运行时、编辑器、EditMode 测试程序集均无报错、无警告。尚未完成场景连续生成及测试执行。
- ❌ 餐车按 E 出发、提示显隐、移除出发按钮的代码已完成，尚未 Play 验证。
- ❌ 完整营地→战斗→营地循环尚未实测。

## 改动文件
- `Assets/_MMF/Scripts/Camp/CampDepart.cs` — 新增，订阅站点事件并加载 `Prototype`。
- `Assets/_MMF/Scripts/UI/CampMenu.cs` — 删除出发按钮引用、监听及对应参数。
- `Assets/_MMF/Editor/CampSceneBuilder.cs` — 添加餐车站点，共用提示生成方法，删除出发按钮生成逻辑，保留重置存档位置。

## 疑问
- 无。

## 决定 / 假设
- 复用 `CampPlayerInput` 已有的面板交互拦截及提示隐藏逻辑。
- 根据显示物体高度计算提示位置，保持篝火原有提示高度。

## 用户需要在 Unity 里做的事
1. 运行 `MMF/Build Camp Scene`，建议连续运行三次。
2. 打开 `Camp.unity`，按 Play。
3. 篝火旁按 E 升级，关闭面板后走到餐车旁按 E 出发。
4. 战败后按 R 回营地，验证升级及再次出发。

## 已知问题 / 未完成
- 电脑操作工具未获准控制 Unity，`Camp.unity` 尚未重新生成，需执行上述菜单后才能体验新功能。
- EditMode 测试及完整试玩仍待验证。