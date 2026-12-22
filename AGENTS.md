# AGENTS.md — 桌宠角色自动换肤操作规范

当用户要求把本仓库的桌宠替换成一个新的角色/OC/宠物形象时，请严格按以下 5 步执行：

## 1. 确认需要生成的 8 个贴纸状态
每个状态对应一张 `512×512`、透明背景（推荐带纯白 `#FFFFFF` 贴纸外描边）的 PNG：

- `idle.png` — 乖巧待机（日常放松微笑）
- `happy.png` — 开心撒欢（欢呼跳跃、庆祝）
- `petted.png` — 被撸享受（闭眼 `^ω^`、害羞冒爱心）
- `nuzzle.png` — 蹭屏撒娇（贴脸撒娇、抱抱枕或贴近屏幕）
- `tired_meow.png` — 玩累求撸（犯困垂耳、提醒主人摸头）
- `hungry.png` — 微饿找粮（抱空碗或眼巴巴想吃 Token）
- `starving_math.png` — 饿疯爆算高数（戴眼镜/狂写数学公式 `∫ ∑ π ∞` 啃 Token）
- `full_sleepy.png` — 吃饱打盹（幸福打盹，表示零 Token 消耗）

## 2. 保持画风统一与无损抠图
- 若使用生图工具，建议先生成 `idle.png` 让用户确认，再以 `idle.png` + 用户原图同时作为风格锚点生成其余 7 张。
- 生成时使用纯色高对比背景（如纯绿 `#00FF00`），并预留四周安全留白防止贴纸白边被裁切。
- **抠图避坑**：请使用**从图片四边出发的边缘漫水填充（BFS Flood-Fill）**去除外部背景，并仅在背景边界 2px 内做去绿边羽化——避免误抠角色内部的绿色瞳孔或衣物。

## 3. 同步覆盖两套端侧资源
将处理好的 8 张 `512×512` 透明 PNG 同时覆盖写入：
- `desktop/Assets/Stickers/<state>.png`（Windows 原生 WPF 桌宠）
- `web/assets/stickers/<state>.png`（零依赖网页版桌宠）

## 4. 可选：同步定制角色名称与台词
- 桌面端台词与窗口名称位于 `desktop/PetWindow.xaml.cs`（`PetLines`、`NuzzleLines`、`TiredLines`、`ShowBubble(...)`、`UpdateTrayTooltip()`）。
- 网页端台词与名称位于 `web/index.html`（`.pet-title`）与 `web/js/petEngine.js`（`LINES` 对象）。

## 5. 编译验证
运行以下命令确认桌面端零报错编译并复制最新贴纸到输出目录：
```powershell
dotnet build desktop/GeminiCatPet.csproj -c Release
```
完成后提示用户直接双击 `desktop/启动桌面小猫.bat` 或 `web/index.html` 即可看到全新角色！
