# ✦ Gemini Token Cat Pet · Paper朱原创双龙星猫桌宠（v2.0）

<p align="center">
  <img src="docs/banner.png" alt="Gemini Token Cat Pet v2.0 Paper朱原创形象横幅" width="780" />
</p>

<p align="center">
  <strong>一只 100% 纯透明无边框 Windows 桌宠（附零依赖网页版）</strong><br/>
  平时蹭鼠标撒娇、玩累喵喵求撸；饱了零消耗打盹，<strong>一饿就戴上金丝眼镜狂算高数吃掉你的 AI Token！</strong>
</p>

<p align="center">
  📺 作者频道：<strong>Paper朱</strong>（B站 &amp; YouTube 同名） · GitHub：<a href="https://github.com/PUBG11S1">@PUBG11S1</a>
</p>

---

## ✨ 项目特色 / Features

- **🪟 纯透明无边框 Windows 桌面悬浮（零多余 UI）**
  - 基于原生 `.NET 10 + WPF` 构建，周围空白区域 **100% 透明且鼠标直接穿透**，不挡写代码、看论文、剪视频或打游戏。
  - 所有状态查看、数学草稿纸与 API 设置全部收进**右键菜单**和**系统托盘图标**，桌面干干净净。
- **🎨 Paper朱原创「双龙星猫」v2.0 透明贴纸表情包**
  - 乖巧待机（手捧金色折纸飞机）/ 开心撒欢（比耶 + 折纸千纸鹤）/ 被撸享受（托腮猫猫趴 `^ω^`）/ 蹭屏撒娇（抱 Gemini 四角星抱枕）/ 玩累喵喵求撸 / 微饿找粮 / 饿疯爆算高数（戴金丝学者眼镜 + 啃星星饼干 + 全息数学板）/ 吃饱打盹。
- **🫶 沉浸式桌面陪伴 & 零外链合成音效**
  - **随时撸猫**：鼠标滑过脑袋或点击立刻触发摸头杀、冒爱心、内置 PCM 合成呼噜声与喵叫。
  - **主动蹭鼠标撒娇**：空闲时会悄悄溜达到你真实鼠标旁贴贴蹭蹭（礼貌避开点击区）。
  - **玩累提醒**：玩耍精力下降会轻轻「喵~」提醒主人摸头充电。
- **🥣 饥饿驱动的「数学题烧 Token」猫粮机制**
  - **饱食且开心（≥ 72%）**：**0 消耗**，一道数学题都不做，安心陪伴打盹。
  - **微饿（40%–71%）**：算简单四则运算 / 一元方程（~50–100 tokens）。
  - **饿疯了（< 40%）**：戴上金丝眼镜打开全息数学板！狂推**高斯核十阶泰勒展开、极坐标高斯积分、傅里叶变换、4×4 矩阵谱分解、巴塞尔问题 $\zeta(2)=\pi^2/6$**，大口狂炫 Token 直到吃饱！
- **🔌 双模式三通道 + 防烧爆安全阀**
  - **本地安全模拟池（默认）**：零花费完整体验流式高数演算与额度曲线。
  - **本地 Ollama / OpenAI 兼容接口**：支持直连本机显卡算力（如 `http://localhost:11434/v1`）或 DeepSeek / 任意 OpenAI 兼容网关。
  - **Google Gemini API**：直读官方 `usageMetadata.totalTokenCount`。
  - 内置 **单日消耗安全上限** 与一键 **「🔒 停嘴锁」**，挂机也不怕账单爆炸。

<p align="center">
  <img src="docs/stickers-preview.png" alt="Paper朱原创双龙星猫 v2.0 贴纸总览" width="780" />
</p>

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
├── desktop/                     # Windows 原生纯透明 WPF 桌宠（.NET 10）
│   ├── GeminiCatPet.csproj
│   ├── PetWindow.xaml(.cs)      # 无边框透明悬浮窗、60fps 物理与桌面游走/蹭屏/撸猫
│   ├── TokenEngine.cs           # 双模式 Token 引擎（本地模拟 / Gemini / Ollama & OpenAI）
│   ├── MathBank.cs              # 三阶梯动态数学题库与高数推导生成器
│   ├── SoundSynth.cs            # 零外部文件 16-bit PCM 喵叫/呼噜/音效合成器
│   ├── Dialogs.cs               # 按需呼出的设置弹窗 & 实时数学草稿纸账单弹窗
│   ├── Models.cs                # 本地配置与每日消耗持久化（%LocalAppData%\GeminiCatPet）
│   └── Assets/Stickers/         # Paper朱原创 v2.0 透明贴纸 PNG（仅限非商用）
├── web/                         # 零构建依赖的网页版桌宠与完整星空看板
│   ├── index.html / styles.css
│   ├── js/                      # petEngine / tokenEngine / mathBank / sound / app
│   └── assets/stickers/         # Paper朱原创 v2.0 透明贴纸 PNG（仅限非商用）
└── docs/                        # README 展示图
```

---

## 🛡 隐私与安全说明

- 你的 API Key 与配置仅保存在本机（桌面版位于 `%LocalAppData%\GeminiCatPet\config.json`，网页版位于浏览器 `localStorage`），**不会上传到任何第三方服务器**。
- 强烈建议在接入真实付费 API 时开启 **单日 Token 消耗安全上限**，不需要时可随时在右键菜单打开 **「🔒 停嘴锁」**。

---

## 📄 License（代码与美术资产分离授权）

- **源代码**：遵循 [MIT License](LICENSE) 开源。
- **美术与贴纸资产**（`desktop/Assets/Stickers/`、`web/assets/stickers/`、`docs/`）：版权归 Paper朱（`PUBG11S1`）所有，**禁止用于商业用途**，仅允许个人非商业运行与学习交流；如需替换为自己的角色贴纸，直接覆盖同名 PNG 文件即可。
