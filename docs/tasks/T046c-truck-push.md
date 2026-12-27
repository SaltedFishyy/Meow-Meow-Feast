# T046c — 车身把挡路的轻轻推开

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"大地图和开车 / 开车"第 5 条。

## 目标
车开过去时，车外的顾客、丧尸、动物、地上的东西被车身推到旁边，不受伤，车不停、不减速。

## 要做的事
1. **`Scripts/Truck/TruckPush.cs`**（挂在餐车上，由 `TruckDrive` 每走一步调用一次，在 `TruckRiders` 之后）：移动之前在车外、移动之后和 `ExteriorRect` 重叠的，挪到车身外面刚好贴着。对象：走动的顾客、晕倒在地上的顾客、丧尸、动物、地上的东西、车外的玩家。
   - 先往车开的方向推，留一点往两边滑的分量，让他们最后从车旁边滑开，不会一直贴着车头被推到地图另一头 🟡。
   - 推的时候不能出地图、不能进固定障碍（和 `TruckDrive` 用同一个 LayerMask）；前面没地方了就沿边滑到最近的空位。任何时候都不能留在车身里、墙里，也不能穿到车里面。
   - 正被车里的顾客占着的、被扛着的、坐着的不算。推不算打中：不扣血、不算晕的次数、不让他们还手、动物不逃跑。
   - 丧尸正在扑、被武器推着、被抓着时也要正确（参考 `MonsterSkillTarget.TranslateMotion`）。
2. **蘑菇**：`MushroomSpot` 的点被车身盖住时，长着的蘑菇藏起来、不能捡，车走了再出现；这段时间重新长出来的计时照常走。`WorldItem` 不受上面第 1 条推（它是长在那里的，不是掉在地上的）。
3. 不在每帧 `FindObjectsByType`，不产生 GC。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：四个方向和斜着推、推到地图边和角、障碍旁边、一次推好几个、原来就在车里的不受影响
- [ ] Play：全速从走动的顾客、晕倒的顾客、丧尸、动物、地上的肉上开过去，全程没有一个中心点进到 `ExteriorRect` 里，血量 / 晕的次数 / 状态不变，车速不变；把他们挤到地图角上也一样；车停在蘑菇点上、开走后蘑菇还在
- [ ] `Combat Prototype` 场景没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Truck/TruckPush.cs`、`Tests/EditMode/TruckPushTests.cs` | 新增 | |
| `Scripts/Truck/TruckDrive.cs`、`Editor/PrototypeSceneBuilder.cs` | 修改 | 只接上 |
| `MushroomSpot` 脚本、`Editor/SceneBuild/Prototype/PrototypeForage.cs` | 修改 | 第 2 条 |
| `Scripts/Data/DriveTuning.cs` | 修改 | 只在推的手感需要可调数值时 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`、`ProjectSettings/`；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
