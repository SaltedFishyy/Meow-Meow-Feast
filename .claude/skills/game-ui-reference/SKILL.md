---
name: game-ui-reference
description: 做 Meow Meow Feast 的游戏界面（HUD、血条、背包栏、锅的画面、结算画面、菜单、提示文字等）之前，先去游戏 UI 参考网站找类似游戏的做法，整理成几个方向给制作人选；做完后截图检查看不看得清、好不好懂。用户说"界面 / UI / HUD / 结算画面 / 血条怎么做""参考别的游戏的界面""这个界面好不好看"时使用。Use before designing or reviewing any in-game UI for this project.
---

# 游戏 UI 参考（Meow Meow Feast 专用）

给用户看的文字一律用中文。本技能只负责**找参考、出方向、做完检查**；做不做、选哪个方向由制作人决定（见 `CLAUDE.md`"不懂就问"），实现照常写任务说明书派给 Codex。

## 1. 先弄清要做的是哪个界面
- 读 `docs/GDD.md` 里相关章节（例如 §5.9 胜负与结算、§5.10 界面），确认这个界面要显示**哪些信息**，已经确认的设计不能改。
- 记下限制：原型阶段美术是占位（`docs/ART.md`，"先丑着"），所以优先**看得清、看得懂**，不追求好看；画面是斜 45° 的 2.5D；界面文字用中文（字体要支持中文）。

## 2. 找参考（用内置浏览器，读页面文字为主）
- **Game UI Database**：https://www.gameuidatabase.com/ —— 上千款游戏的界面截图，可以按界面类型（HUD、血条、背包、结算 / 结果画面、暂停菜单……）和游戏筛选。
- **Interface In Game**：https://interfaceingame.com/ —— 按游戏和界面类型整理的截图库。
- 优先找和我们相近的游戏：
  - 合作做菜、手忙脚乱：《胡闹厨房》系列（Overcooked）、《Plate Up!》
  - 斜视角 2.5D、画风参考：《咩咩启示录》（Cult of the Lamb）
  - 守点 / 塔防、一局制：《Don't Starve Together》、各类 roguelite 动作游戏
- 每个界面看 3～5 个例子就够，不要大量抓取页面。

## 3. 整理给制作人看
- 归纳成 **2～3 个方向**，每个方向写：哪几款游戏这么做、信息放在屏幕哪里、怎么一眼看懂、适合我们的理由、缺点。
- 可以附上参考页面的链接让用户自己点开看；**不要下载或复制别人游戏的图片、图标、字体到项目里**，只学布局和做法。
- 给出 Claude 推荐的方向（标"推荐"），然后用 AskUserQuestion 让用户选。用户选完再写进 GDD / ART.md，再拆任务派 Codex。

## 4. 做完以后检查
- 在 Unity 里进 Play 截图（`unity command --port 7800 capture game_view --output-path <路径> --width 1280 --height 720`，端口用 `unity status --format json` 查），用 Read 看截图。
- 有 `ui-design-review:ui-review` 技能时，用它按"看不看得清、主次、对比度、字大小、信息是否多余"检查截图；有问题的列给用户，按用户决定再派任务修。
- 检查时也看：小窗口（1280×720）下字还看不看得清、和背包栏 / 血条 / 锅的画面有没有挡住、斜视角下有没有被场景物体挡住。
