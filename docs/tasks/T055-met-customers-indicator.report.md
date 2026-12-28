## 完成情况
- ❌ 编译检查通过，运行时和 EditMode 测试程序集均无报错、无警告。尚未验证生成器连续运行 3 次及场景引用。
- ❌ 已新增测试，覆盖未遇到、遇到后持续见过、没有 `_encounter` 三种情况。尚未运行 EditMode 测试。
- ❌ 已实现只显示见过的顾客指引，保留原有距离和显示规则。尚未进行 Play 验证。
- ✅ 新增判断不产生每帧内存分配，无新增无用代码。

## 改动文件
- `Assets/_MMF/Scripts/Combat/Customer.cs` — 新增只读属性 `HasMet`。
- `Assets/_MMF/Scripts/UI/CustomerIndicators.cs` — 跳过未遇到的顾客。
- `Assets/_MMF/Tests/EditMode/CustomerDistributionTests.cs` — 新增两个测试。

## 疑问
- 无。

## 决定 / 假设
- 直接复用 `CustomerEncounter.Waiting`，没有新增可见性判断。
- 测试通过反射设置私有字段，不扩大运行时代码接口。
- 使用 Unity 自带编译器和现有编译参数进行独立编译检查。

## 用户需要在 Unity 里做的事
- 连续运行生成器 3 次，检查场景保存及引用。
- 运行 EditMode 测试。
- 按验收标准进行 Play 验证。

## 已知问题 / 未完成
- Unity 编辑器内的生成器、测试和试玩验收尚未执行。
- 仅修改指定的三个文件，换行符保持不变，`git diff --check` 通过。