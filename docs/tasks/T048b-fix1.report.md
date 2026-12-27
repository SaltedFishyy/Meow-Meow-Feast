## 完成情况
- ✅ 香味圈改为生成独立的 512×512 贴图，带平滑外缘和亮边，启用双线性过滤、无压缩及 mipmap。
- ✅ 保持直径为香味半径的两倍，透明度控制圆内，边线按比例变化。
- ✅ 车两侧等待点纵向间距至少 1.6 格，横向间距和换边逻辑保持不变。
- ✅ 新增间距测试，离线执行通过。三个相关程序集均编译成功。

## 改动文件
- `Editor/SceneBuild/Prototype/PrototypeScent.cs` — 生成并使用专属香味圈贴图。
- `Scripts/Combat/CustomerScent.cs` — 调整纵向搜索步长及占位检查。
- `Scripts/Truck/TruckScent.cs` — 补偿贴图内部透明度。
- `Tests/EditMode/ScentTests.cs` — 新增纵横间距测试。

## 疑问（需要确认，没有就写"无"）
- 无。

## 决定 / 假设
- 圆内贴图 Alpha 为 0.8，边线为 1，边线亮度随透明度同比变化。
- 保留原文件换行符和编码，未修改 `WhiteCircle.png`、场景或 `.asset`。

## 用户需要在 Unity 里做的事
- 运行 `MMF → Build Prototype Scene`，生成新贴图并更新场景，然后按 Play 检查显示效果。

## 已知问题 / 未完成
- 尚未在 Unity 内验证实际画面、连续三次生成场景及完整 EditMode 测试。
- 离线编译存在其他脚本已有的 CS0649 警告，本次修改未产生编译错误。