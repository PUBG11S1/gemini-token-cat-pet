# ✦ Gemini Token Cat Pet · 可替换形象桌宠（v2.0）

<p align="center">
  <img src="docs/banner.png" alt="Gemini Token Cat Pet 可替换形象桌宠横幅" width="780" />
</p>

<p align="center">
  <strong>一只 100% 纯透明无边框 Windows 可替换形象桌宠（附零依赖网页版）</strong><br/>
  默认内置双龙星猫贴纸，<strong>支持随时替换成任意你喜欢的二次元角色 / OC / 宠物</strong>！<br/>
  平时蹭鼠标撒娇、玩累喵喵求撸；饱了零消耗打盹，<strong>一饿就狂算高数吃掉你的 AI Token！</strong>
</p>

<p align="center">
  📺 作者频道：<strong>Paper朱</strong>（B站 &amp; YouTube 同名） · GitHub：<a href="https://github.com/PUBG11S1">@PUBG11S1</a>
</p>

---

## ✨ 项目特色 / Features

- **🪟 纯透明无边框 Windows 桌面悬浮（零多余 UI）**
  - 基于原生 `.NET 10 + WPF` 构建，周围空白区域 **100% 透明且鼠标直接穿透**，不挡写代码、看论文、剪视频或打游戏。
  - 所有状态查看、数学草稿纸与 API 设置全部收进**右键菜单**和**系统托盘图标**，桌面干干净净。
- **🎨 可自由替换的 8 态透明贴纸体系**
  - 全部表情与状态由 8 张标准命名的透明 PNG 驱动，**零代码修改即可换肤**，还内置了 `AGENTS.md` 让 AI Agent 一句话帮你全自动重绘并替换角色！
- **🫶 沉浸式桌面陪伴 & 零外链合成音效**
  - **随时撸猫**：鼠标滑过脑袋或点击立刻触发摸头、冒爱心、内置 PCM 合成呼噜声与喵叫。
  - **主动蹭鼠标撒娇**：空闲时会悄悄溜达到你真实鼠标旁贴贴蹭蹭（礼貌避开点击区）。
  - **玩累提醒**：玩耍精力下降会轻轻「喵~」提醒主人摸头充电。
- **🥣 饥饿驱动的「数学题烧 Token」猫粮机制**
  - **饱食且开心（≥ 72%）**：**0 消耗**，一道数学题都不做，安心陪伴打盹。
  - **微饿（40%–71%）**：算简单四则运算 / 一元方程（~50–100 tokens）。
  - **饿疯了（< 40%）**：狂推**高斯核十阶泰勒展开、极坐标高斯积分、傅里叶变换、4×4 矩阵谱分解、巴塞尔问题 $\zeta(2)=\pi^2/6$**，大口狂炫 Token 直到吃饱！
- **🔌 双模式三通道 + 防烧爆安全阀**
  - **本地安全模拟池（默认）**：零花费完整体验流式高数演算与额度曲线。
  - **本地 Ollama / OpenAI 兼容接口**：支持直连本机显卡算力（如 `http://localhost:11434/v1`）或 DeepSeek / 任意 OpenAI 兼容网关。
  - **Google Gemini API**：直读官方 `usageMetadata.totalTokenCount`。
  - 内置 **单日消耗安全上限** 与一键 **「🔒 停嘴锁」**，挂机也不怕账单爆炸。

<p align="center">
  <img src="docs/stickers-preview.png" alt="内置 8 态透明贴纸示例" width="780" />
</p>

---

## 🎨 换肤指南：教 AI Agent 一键替换成你自己的角色形象

无论你是想换成自己的 **OC / 虚拟形象 / 喜欢的动漫角色 / 自家真猫真狗**，都有两种超简单的方式：

### 方法一：交给 AI Agent 全自动换肤（推荐 ✨）

本仓库根目录已内置 [AGENTS.md](AGENTS.md) 换肤规范。把仓库克隆到本地后，用 **Antigravity、Cursor、Claude Code、Codex** 等任意 AI Coding Agent 打开本仓库，**上传 1 张你的目标角色立绘/照片**，直接复制发送下面这段提示词即可：

```text
请阅读仓库里的 AGENTS.md，把这套桌宠的 8 张表情包贴纸替换成我上传的这个角色形象：
1. 严格参考我发给你的角色外貌、服装与配饰，用统一的 Q 版白边贴纸风格，在纯绿底（#00FF00）上分别生成以下 8 个状态的 1:1 贴纸：
   idle.png（待机）、happy.png（开心）、petted.png（被撸享受）、nuzzle.png（蹭屏撒娇）、
   tired_meow.png（玩累求撸）、hungry.png（微饿找粮）、starving_math.png（饿疯爆算高数）、full_sleepy.png（吃饱打盹）。
2. 使用「边缘漫水抠图（BFS Flood-Fill）」去除外部绿底（保护角色内部绿瞳/绿衣不被误抠），裁切缩放为 512x512 透明底 PNG。
3. 同步覆盖替换 `desktop/Assets/Stickers/` 和 `web/assets/stickers/` 下的全部 8 个同名文件。
4. 顺手把 `desktop/PetWindow.xaml.cs` 和 `web/js/petEngine.js` 里的角色名字与台词改成贴合我新角色的风格。
5. 执行 `dotnet build desktop/GeminiCatPet.csproj -c Release` 重新编译桌面版并验证可正常运行。
```

> 💡 **小技巧**：如果希望 Agent 严格统一 8 张图的画风，可以先让它只生成 `idle.png` 让你审图，确认满意后再把 `idle.png` 作为参考锚点批量生成其余 7 张。

### 方法二：手动覆盖替换（零代码修改）

只需准备 **8 张透明底 PNG（推荐 `512×512`，带白边贴纸效果更佳）**，按下方固定文件名同时覆盖到 **`desktop/Assets/Stickers/`** 和 **`web/assets/stickers/`** 两个目录即可：

| 文件名 | 触发状态 | 建议动作/表情 |
| :--- | :--- | :--- |
| `idle.png` | 乖巧待机 | 日常放松微笑、歪头待机 |
| `happy.png` | 开心撒欢 | 欢呼跳跃、比耶或挥手庆祝 |
| `petted.png` | 被撸享受 | 闭眼 `^ω^`、害羞冒爱心、享受摸头 |
| `nuzzle.png` | 蹭屏撒娇 | 贴脸蹭蹭、抱抱枕或向鼠标撒娇 |
| `tired_meow.png` | 玩累求撸 | 犯困垂耳、喵喵叫提醒主人摸头 |
| `hungry.png` | 微饿找粮 | 抱空碗、眼巴巴等投喂 Token |
| `starving_math.png` | 饿疯爆算高数 | 戴眼镜/爆气狂写微积分公式啃 Token |
| `full_sleepy.png` | 吃饱打盹 | 抱肚子或抱枕头幸福打盹（零消耗） |

替换完图片后：
- **网页版**：直接刷新 `web/index.html` 立即生效；
- **Windows 桌面版**：在 `desktop/` 目录运行一次 `dotnet build -c Release` 即可重新打包进 `GeminiCatPet.exe`。

---

## 🚀 快速开始 / Quick Start

### 方式一：原生 Windows 纯透明桌面版（推荐 · `desktop/`）

**环境要求**：Windows 10 / 11 + [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)（含 Windows Desktop Runtime）

```powershell
# 克隆仓库
git clone https://github.com/PUBG11S1/gemini-token-cat-pet.git
cd gemini-token-cat-pet/desktop

# 编译并启动到桌面
dotnet build -c Release
.\bin\Release\net10.0-windows\GeminiCatPet.exe
```

> 启动后桌宠会直接浮现在桌面右下角：**鼠标滑过/左键点击**即可撸猫，**按住左键**自由拖曳，**右键小猫**（或右下角系统托盘图标）查看 Token 消耗额度、打开数学草稿纸或配置 API。

### 方式二：零依赖网页版（`web/`）

无需安装 Node.js 或构建工具：
- 直接双击 `web/index.html` 即可在浏览器运行；
- 或双击 `web/启动桌宠.bat` 启动内置 PowerShell 本地服务（`http://127.0.0.1:8765/`）。

---

## 📁 项目结构 / Project Structure

```text
gemini-token-cat-pet/
├── AGENTS.md                    # 给 AI Agent 看的自动换肤操作规范
├── desktop/                     # Windows 原生纯透明 WPF 桌宠（.NET 10）
│   ├── GeminiCatPet.csproj
│   ├── PetWindow.xaml(.cs)      # 无边框透明悬浮窗、60fps 物理与桌面游走/蹭屏/撸猫
│   ├── TokenEngine.cs           # 双模式 Token 引擎（本地模拟 / Gemini / Ollama & OpenAI）
│   ├── MathBank.cs              # 三阶梯动态数学题库与高数推导生成器
│   ├── SoundSynth.cs            # 零外部文件 16-bit PCM 喵叫/呼噜/音效合成器
│   ├── Dialogs.cs               # 按需呼出的设置弹窗 & 实时数学草稿纸账单弹窗
│   ├── Models.cs                # 本地配置与每日消耗持久化（%LocalAppData%\GeminiCatPet）
│   └── Assets/Stickers/         # 8 张透明贴纸 PNG（直接覆盖即可换肤）
├── web/                         # 零构建依赖的网页版桌宠与完整星空看板
│   ├── index.html / styles.css
│   ├── js/                      # petEngine / tokenEngine / mathBank / sound / app
│   └── assets/stickers/         # 8 张透明贴纸 PNG（直接覆盖即可换肤）
└── docs/                        # README 展示图
```

---

## 🛡 隐私与安全说明

- 你的 API Key 与配置仅保存在本机（桌面版位于 `%LocalAppData%\GeminiCatPet\config.json`，网页版位于浏览器 `localStorage`），**不会上传到任何第三方服务器**。
- 强烈建议在接入真实付费 API 时开启 **单日 Token 消耗安全上限**，不需要时可随时在右键菜单打开 **「🔒 停嘴锁」**。

---

## 📄 License

本项目基于 [MIT License](LICENSE) 开源。欢迎 Star、Fork、换上你自己的角色形象并分享给更多人！
