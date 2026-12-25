## 完成情况
- ❌ 编译检查通过，运行时、编辑器、EditMode 测试程序集均无报错、无警告。尚未执行三次场景生成验证。
- ❌ 已补充餐桌判断测试，尚未运行 EditMode 测试。
- ❌ 已实现桌上菜品、阴影和进度条，沿用现有吃饭时长，尚未进行四人满座试玩。
- ❌ 已实现「按 E 上菜」提示及优先级，尚未试玩验证。
- ❌ 已删除投掷喂饭逻辑，保留反弹、落地和拾取逻辑，尚未试玩验证。
- ❌ 丧尸和墙壁的碰撞计算保持不变，尚未试玩验证。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/UI/DiningTableView.cs` — 新增菜品、阴影和进度条显示。
- `Scripts/Truck/DiningTable.cs` — 新增只读 `CanServe` 判断。
- `Scripts/Player/PlayerServe.cs` — 公开上菜条件和餐桌位置。
- `Scripts/UI/CarryPrompt.cs` — 增加上菜提示及优先级。
- `Scripts/Player/ThrownItem.cs` — 删除投掷喂饭、顾客缓存及相关提前返回逻辑。
- `Scripts/Data/ItemDefinition.cs` — 更新 `FoodKind` 注释。
- `Editor/SceneBuild/Prototype/PrototypeSeats.cs` — 创建显示对象并连接引用。
- `Tests/EditMode/DiningTableTests.cs` — 增加上菜条件及无副作用测试。

## 疑问（需要确认，没有就写"无"）
- 无。

## 决定 / 假设（仅限技术层面）
- 菜品显示使用餐桌的同级物体，避免继承餐桌缩放。
- 复用 `UprightVisual` 和现有阴影素材，通过排序组及朝镜头偏移避免遮挡。
- 使用 Unity 自带的 Roslyn 编译器进行独立编译检查。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行场景生成器，连续三次确认保存成功。
2. 运行 EditMode 测试。
3. 打开 `Prototype.unity` 按 Play，绑好顾客，选中煎肉走到桌边，看到「按 E 上菜」后按 E，检查菜品及进度条。
4. 右键向坐着的顾客扔煎肉，检查反弹、拾取和顾客进度。

## 已知问题 / 未完成
- Unity 场景生成、EditMode 实际运行及 Play 验收待完成。
- `git diff --check` 通过。未修改场景、数值资产或清单外文件，未提交 Git。