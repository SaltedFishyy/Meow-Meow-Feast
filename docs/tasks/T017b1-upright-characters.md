# T017b1 — 画面 2.5D ②a：玩家、团子、顾客立起来，脚下影子

> 给 Codex：先读 `AGENTS.md`，再读本说明书、`docs/ART.md`（尤其 §3、§4）。
> T017a 已完成：镜头是透视的，绕 X 轴斜着看（`FollowCamera`，俯角在 `CameraTuning.Pitch`），地面是 XY 平面 z = 0，"往上"是 **−Z**。玩法和 Physics2D 都在 XY 平面上，**不动**。
> 现在所有图片都平铺在地上。这一步只把**角色**（玩家、咒化团子、顾客）立起来。掉落物、扔出去的东西、锅台、餐车留给后面。

## 现状
- 玩家：根物体 `Player`（刚体 + 碰撞体），图片在子物体 `Player Visual` 上（`PlayerHitReaction._renderer`、`PlayerDownedView._visual` 引用它；倒地时 `PlayerDownedView` 压扁缩放 + 变灰）。头顶还有 `Held Item` 小图标（`PlayerBackpack._heldIcon`，也用来显示失败的"x"）和倒地倒计时 `Revive Countdown`（TextMesh）。
- 团子 / 顾客：生成器 `CreateMonster` 建的，**`SpriteRenderer` 在根物体上**（和刚体、碰撞体同一个物体）。`Monster`、`MonsterAttack`、`Customer` 在 `Awake` 里 `GetComponent<SpriteRenderer>()` 改颜色（闪白、蹲一下闪橙、净化变白）。顾客头顶有世界空间 Canvas "饿"（`Hunger Icon`）。

## 目标
1. **新组件**（例如 `MMF.Core.UprightVisual`，放在图片那个子物体上）：每帧（`LateUpdate`）让图片**面向镜头**（和镜头同一个旋转，像咩咩启示录那样），并且让图片的**下边缘踩在地上**（父物体所在的地面点），所以角色是"站"在自己的位置上的。不改父物体（刚体、碰撞体）的旋转和位置。图片原来的大小不变。镜头俯角在 Play 中被调了也要跟着变。
2. **玩家**：`Player Visual` 加这个组件。头顶的 `Held Item` 图标和 `Revive Countdown` 也要立起来、面向镜头，位置在立起来的角色**头顶上方**（不是地面上的 +Y 方向）。倒地时照样压扁、变灰（压扁朝"躺在地上"的感觉即可，粗稿不要求完美）。
3. **团子和顾客**：生成器把图片从根物体挪到一个子物体（例如 `Visual`），加这个组件。`Monster`、`MonsterAttack`、`Customer` 取 `SpriteRenderer` 的地方改成取子物体上的（`GetComponentInChildren` 在 `Awake` 里缓存，或者序列化引用，你选，回报说明）。闪白、闪橙、净化变白都照旧。顾客的"饿"放在立起来的头顶上方、面向镜头。
4. **脚下影子**：玩家、团子、顾客脚下各一个**平铺在地上**的半透明深色椭圆（占位），跟着角色走，大小约角色宽度。生成器建一个圆形占位贴图（类似现有的 `WhiteSquare.png` 的做法；已经存在就不覆盖）。顾客被净化消失、团子死亡时影子跟着一起消失（是子物体自然就会）。
5. **前后遮挡**：站着的角色之间、角色和地上的东西之间，离镜头远（世界 +Y 方向）的画在后面、近的画在前面。做法：在生成器里把 2D 渲染器（`Assets/Settings/Renderer2D.asset`）的透明排序设成 Custom Axis (0, 1, 0)，站着的角色用同一个 sorting order；平铺在地上的东西（地面、车地板、影子）用更小的 order，永远在站着的角色下面。车墙这次还是平的，暂时保持原样（T017c 再处理车）。

## 这次不做（留给后面）
- 掉落物、扔出去的东西、锅台、锅里的食物、头顶小锅画面、举锅台的放置预览（T017b2）
- 餐车、车墙立体，进车前墙透明（T017c）
- 光照（T017d）

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，引用都不为空；全部 EditMode 测试通过
- [ ] Play：玩家、团子、顾客的图片立在地上、面向镜头，脚踩在原来的位置；走路、碰撞、被打、挤开怪物和以前一样
- [ ] 脚下有影子，跟着走
- [ ] 角色前后遮挡对：在团子上方（画面上面）的角色被它挡住，下方的挡住它
- [ ] 闪白、蹲一下闪橙、顾客净化变白、倒地压扁变灰、倒计时、头顶物品图标和"x"、顾客的"饿"都还在，位置在头顶上方
- [ ] 数值窗口里把"镜头俯角"改成 90 时，图片还是能看见（面向镜头）

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Core/UprightVisual.cs`（名字可以自己定） | 新增 | 面向镜头、脚踩地面 |
| `Assets/_MMF/Scripts/Combat/Monster.cs` | 修改 | 只改取 `SpriteRenderer` 的地方 |
| `Assets/_MMF/Scripts/Combat/MonsterAttack.cs` | 修改 | 只改取 `SpriteRenderer` 的地方 |
| `Assets/_MMF/Scripts/Combat/Customer.cs` | 修改 | 只改取 `SpriteRenderer` 的地方 |
| `Assets/_MMF/Scripts/Player/PlayerDownedView.cs` | 修改（只在需要时） | 倒地压扁 / 倒计时位置适配立起来的图片 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 角色图片子物体、影子、圆形贴图、排序设置、引用 |
| `Assets/_MMF/Art/Placeholder/` 下圆形贴图 | 由生成器创建 | — |
| `Assets/Settings/Renderer2D.asset` | 由生成器更新 | 只改透明排序 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**（LF）、不加 / 删 BOM）
- 不改玩法、Physics2D、数值
- `Update` / `LateUpdate` 里不要 `Find`、`GetComponent`、分配垃圾（镜头引用在 `Awake` / `Start` 缓存）
- 有不清楚的地方写进回报的"疑问"，不要自己决定

## 给用户的试玩步骤
1. Play：玩家（橙）、团子（紫）、顾客（粉）都立在地上，脚下有影子。
2. 绕着团子走：在它上方时被它挡住，在下方时挡住它。
