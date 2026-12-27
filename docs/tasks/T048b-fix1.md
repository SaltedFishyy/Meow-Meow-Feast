# T048b 补充 1 — 香味圈的边、车两侧排队的间距

> 给 Codex：先读 `AGENTS.md`、`docs/tasks/T048b-cooking-scent.md`，再读本说明。T048b 的代码已经在工作区里（还没提交），在它上面改。

功能实测都对，只改这两处显示问题，其他不动：

1. **圈的边是大锯齿**：现在用 `WhiteCircle.png`（很小）放大到直径 36。改成生成器另画一张 `Art/Placeholder/ScentCircle.png`：512×512，白色，圆里半透明均匀，靠边一圈（约半径的 1.5%）稍微亮一点当作边线，最外缘平滑过渡到透明（抗锯齿）。双线性过滤、不压缩、开 mipmap。做法照 `PrototypeWorld.TreeSprite`。`WhiteCircle.png` 不动。直径仍然等于 2 × 香味半径。"圈的透明度"调的是圆里面的透明度，边线跟着它按比例变。
2. **车左右两侧排队的顾客上下挤在一起，脸被挡住**：竖起来的人在 45° 镜头下会挡住后面的人。上下方向相邻的两个等待点至少隔 1.6 格（写成常量），左右方向保持现在的间距。规则写在 `CustomerScent` 里，位置不够时照旧换到车的其他边。

## 要改的文件
`Editor/SceneBuild/Prototype/PrototypeScent.cs`、`Scripts/Combat/CustomerScent.cs`、`Scripts/Truck/TruckScent.cs`（只在需要时）、`Tests/EditMode/ScentTests.cs`（加一条间距测试）。

其他规则和 T048b 一样：不改换行符 / 格式，不手改场景和 `.asset`。
