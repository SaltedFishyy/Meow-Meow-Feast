## 完成情况
- ❌ 编译检查通过，未发现报错或警告。尚未完成场景连续生成 3 次和 EditMode 测试运行。
- ✅ 新增“画面”数值组，子弹高度默认 0.4，支持 Play 中实时调整。
- ✅ 子弹复用 `UprightVisual`，在身体高度飞行，脚下影子随子弹大小变化。
- ✅ 子弹与角色使用相同的排序规则，按地面 Y 坐标遮挡。
- ✅ 命中判定、速度、大小及范围提示代码均未修改。
- ✅ 高度设为 0 时，子弹图片底部落在影子中心。
- ✅ 未修改角色和物品的立体显示代码。

以上画面效果已完成代码实现，尚待 Play 实测。

## 改动文件
- `Assets/_MMF/Scripts/Data/VisualTuning.cs` — 新增画面数值组。
- `Assets/_MMF/Scripts/Combat/WorkshopWeaponView.cs` — 修改子弹显示、影子和对象池更新。
- `Assets/_MMF/Scripts/Combat/WorkshopWeaponController.cs` — 传递画面数值及影子图片引用。
- `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` — 缺失时创建画面数值文件，并绑定玩家组件。

## 疑问
- 无。

## 决定 / 假设
- 直接偏移子弹图片，保留地面排序基准，无需修改 `UprightVisual.cs`。
- 每帧读取子弹高度，已发射的子弹也会实时响应调整。
- 保留所有已有数值文件及用户修改。

## 用户需要在 Unity 里做的事
1. 运行 `MMF → Build Prototype Scene`，连续生成 3 次。
2. 运行全部 EditMode 测试。
3. 按 Play，走出餐车，选中夹子，朝团子及其旁边射击，检查影子和前后遮挡。
4. 打开 `MMF → 数值 → 画面`，调整子弹高度，包括设为 0。

## 已知问题 / 未完成
- 电脑操作权限未获准控制 Unity，因此无法执行编辑器内验证。
- `VisualTuning.asset` 和 `Prototype.unity` 尚未通过生成器创建或更新。**需要先运行场景生成菜单，新效果才能完整生效。**
- 运行时、编辑器及两个测试程序集均已通过独立编译检查，尚未实际执行测试。