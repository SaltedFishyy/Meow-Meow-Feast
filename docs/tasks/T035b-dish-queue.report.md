## 完成情况
- ❌ 编译检查通过，Runtime 和 EditMode 测试程序集均无报错、无警告。尚未验证生成器连续运行 3 次及场景引用。
- ❌ 已更新并新增 EditMode 测试，尚未在 Unity 中运行。
- ✅ 已实现无人时预摆 4 份菜，第 5 份拒绝上菜，保留手中的菜并沿用原有「x」提示。
- ✅ 已实现按上菜先后逐份进食、每份间隔 4 秒、治愈后剩菜等待下一位顾客。
- ✅ 已实现连续按 E 上菜的逻辑，尚未进行 Play 实机验证。

## 改动文件
- `Assets/_MMF/Scripts/Truck/DishQueue.cs` — 新增，管理固定菜位和进食顺序。
- `Assets/_MMF/Scripts/Truck/DiningTable.cs` — 接入队列，实现自动进食、动态时长和菜位查询。
- `Assets/_MMF/Tests/EditMode/DishQueueTests.cs` — 新增，覆盖放菜顺序、满桌、补位和先进先出。
- `Assets/_MMF/Tests/EditMode/DiningTableTests.cs` — 更新测试，覆盖预摆、后来入座、逐份进食、离席等待及零秒限制。

## 疑问
无。

## 决定 / 假设
- 使用固定数组保存菜位，独立记录上菜顺序。
- 使用 `Time.frameCount` 限制零秒进食每帧最多一份。
- 提供 `DishAt(int)`、`CurrentSlot`、`Progress` 给 T035c，保留 `CurrentDish`。
- `PlayerServe.cs` 现有逻辑和注释均适用，无需修改。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行生成器并检查场景引用。
2. 运行 EditMode 测试。
3. 打开 `Prototype.unity`，按 Play。无人时先放两份煎肉，再绑一个顾客，观察每隔 4 秒吃一份。
4. 无人时连续放满 4 份，再放第 5 份，检查「x」提示及手中菜是否保留。

## 已知问题 / 未完成
- 尚未完成 Unity 内的生成器、EditMode 和 Play 验收。
- 按任务范围，当前画面仍只显示正在吃的那份菜。
- 未修改场景、数值资产或 `LocalPackages/`。