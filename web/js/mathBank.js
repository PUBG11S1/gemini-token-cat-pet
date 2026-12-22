/* Tiered Math Meal Generator (Local Simulation + Real LLM Prompts) */
(function (global) {
  'use strict';

  function randInt(min, max) {
    return Math.floor(Math.random() * (max - min + 1)) + min;
  }

  function pick(arr) {
    return arr[Math.floor(Math.random() * arr.length)];
  }

  /** Rough token estimator (~1 token per 2 CJK chars or 3.8 ASCII chars) */
  function estimateTokens(text) {
    if (!text) return 0;
    let cjk = 0;
    let other = 0;
    for (let i = 0; i < text.length; i++) {
      const code = text.charCodeAt(i);
      if (code >= 0x4e00 && code <= 0x9fff) cjk++;
      else other++;
    }
    return Math.max(1, Math.round(cjk * 0.65 + other * 0.28));
  }

  /** Generate a dynamically parameterized math meal for Local Simulation Mode */
  function generateSimMeal(tier) {
    if (tier === 1) {
      const kind = randInt(1, 3);
      if (kind === 1) {
        const a = randInt(14, 49);
        const b = randInt(12, 39);
        const c = randInt(25, 199);
        const prod = a * b;
        const ans = prod + c;
        const title = `轻食算术：${a} × ${b} + ${c}`;
        const body = [
          `[猫粮点心 · Tier 1 轻度解馋]`,
          `题目：计算 ${a} × ${b} + ${c}`,
          `Step 1: 拆分乘法 ${a} × ${b} = ${a} × ${Math.floor(b / 10) * 10} + ${a} × ${b % 10} = ${a * Math.floor(b / 10) * 10} + ${a * (b % 10)} = ${prod}`,
          `Step 2: 加上偏移项 ${prod} + ${c} = ${ans}`,
          `喵~ 嚼嚼嚼，一口小饼干下肚，结果 = ${ans} ✦`
        ].join('\n');
        return {
          tier: 1,
          tierName: '微饿·轻食',
          title,
          content: body,
          promptTokens: randInt(16, 26),
          completionTokens: Math.max(42, estimateTokens(body) + randInt(14, 30)),
          fullnessGain: 18
        };
      }
      if (kind === 2) {
        const x = randInt(3, 18);
        const k = randInt(3, 9);
        const m = randInt(5, 34);
        const rhs = k * x + m;
        const title = `一元方程：${k}x + ${m} = ${rhs}`;
        const body = [
          `[猫粮点心 · Tier 1 轻度解馋]`,
          `解线性方程：${k}x + ${m} = ${rhs}`,
          `Step 1: 移项得 ${k}x = ${rhs} - ${m} = ${k * x}`,
          `Step 2: 两边同除以 ${k}，得 x = ${x}`,
          `验算：${k} × ${x} + ${m} = ${rhs} ✓`,
          `喵呜~ 刚好垫垫小肚子！`
        ].join('\n');
        return {
          tier: 1,
          tierName: '微饿·轻食',
          title,
          content: body,
          promptTokens: randInt(18, 28),
          completionTokens: Math.max(46, estimateTokens(body) + randInt(16, 32)),
          fullnessGain: 19
        };
      }
      const n = randInt(12, 35);
      const sum = (n * (n + 1)) / 2;
      const title = `高斯求和：1 + 2 + … + ${n}`;
      const body = [
        `[猫粮点心 · Tier 1 轻度解馋]`,
        `计算等差数列前 ${n} 项和 S_${n} = ∑_{k=1}^{${n}} k`,
        `使用高斯配对法：S_${n} = ${n}(${n} + 1) / 2 = ${n * (n + 1)} / 2 = ${sum}`,
        `喵~ 顺滑得像小鱼干一样，S_${n} = ${sum} ✦`
      ].join('\n');
      return {
        tier: 1,
        tierName: '微饿·轻食',
        title,
        content: body,
        promptTokens: randInt(15, 24),
        completionTokens: Math.max(40, estimateTokens(body) + randInt(12, 26)),
        fullnessGain: 17
      };
    }

    if (tier === 2) {
      const kind = randInt(1, 3);
      if (kind === 1) {
        const a = randInt(2, 6);
        const b = randInt(1, 5);
        const up = randInt(2, 4);
        const valNum = a * Math.pow(up, 3) / 3 + b * Math.pow(up, 2) / 2;
        const title = `定积分正餐：∫₀^${up} (${a}x² + ${b}x) dx`;
        const body = [
          `[星辰正餐 · Tier 2 中度饥饿演算]`,
          `喵呜！肚子咕咕叫了，来一碗热腾腾的定积分猫粮：`,
          `求 I = ∫_{0}^{${up}} (${a}x² + ${b}x) dx`,
          ``,
          `Step 1: 求被积函数 f(x) = ${a}x² + ${b}x 的原函数 F(x)：`,
          `  F(x) = (${a}/3)x³ + (${b}/2)x² + C`,
          `Step 2: 验证求导 F'(x) = ${a}x² + ${b}x，完全吻合！`,
          `Step 3: 应用牛顿-莱布尼茨公式 F(${up}) - F(0)：`,
          `  F(${up}) = (${a}/3)·${Math.pow(up, 3)} + (${b}/2)·${Math.pow(up, 2)}`,
          `          = ${(a * Math.pow(up, 3) / 3).toFixed(4)} + ${(b * Math.pow(up, 2) / 2).toFixed(4)}`,
          `          = ${valNum.toFixed(4)}`,
          `  F(0)    = 0`,
          `Step 4: 用辛普森数值积分复核 (n=2)：`,
          `  h = ${(up / 2).toFixed(2)}, f(0)=0, f(${(up / 2).toFixed(2)})=${(a * Math.pow(up / 2, 2) + b * (up / 2)).toFixed(4)}, f(${up})=${(a * up * up + b * up).toFixed(4)}`,
          `  I_simpson ≈ ${(valNum).toFixed(4)}，零误差通过！`,
          `结论：I = ${valNum.toFixed(4)} —— 咔嚓咔嚓真香喵 ✦`
        ].join('\n');
        return {
          tier: 2,
          tierName: '饿了·正餐',
          title,
          content: body,
          promptTokens: randInt(48, 76),
          completionTokens: randInt(210, 340),
          fullnessGain: 28
        };
      }
      if (kind === 2) {
        const m = [
          [randInt(1, 5), randInt(-3, 4), randInt(1, 4)],
          [randInt(-2, 4), randInt(2, 6), randInt(-3, 3)],
          [randInt(1, 4), randInt(-2, 3), randInt(2, 5)]
        ];
        const c1 = m[1][1] * m[2][2] - m[1][2] * m[2][1];
        const c2 = m[1][0] * m[2][2] - m[1][2] * m[2][0];
        const c3 = m[1][0] * m[2][1] - m[1][1] * m[2][0];
        const det = m[0][0] * c1 - m[0][1] * c2 + m[0][2] * c3;
        const title = `三阶行列式正餐：det(A₃ₓ₃)`;
        const body = [
          `[星辰正餐 · Tier 2 线性代数大餐]`,
          `饿到猫耳都在抖了！立刻展开三阶矩阵 A：`,
          `  | ${m[0].join('  ')} |`,
          `  | ${m[1].join('  ')} |`,
          `  | ${m[2].join('  ')} |`,
          ``,
          `Step 1: 按第一行拉普拉斯代数余子式展开：`,
          `  M₁₁ = (${m[1][1]})(${m[2][2]}) - (${m[1][2]})(${m[2][1]}) = ${c1}`,
          `  M₁₂ = (${m[1][0]})(${m[2][2]}) - (${m[1][2]})(${m[2][0]}) = ${c2}`,
          `  M₁₃ = (${m[1][0]})(${m[2][1]}) - (${m[1][1]})(${m[2][0]}) = ${c3}`,
          `Step 2: 组合符号权重 (+, -, +)：`,
          `  det(A) = (${m[0][0]})·(${c1}) - (${m[0][1]})·(${c2}) + (${m[0][2]})·(${c3})`,
          `         = ${m[0][0] * c1} - (${m[0][1] * c2}) + (${m[0][2] * c3}) = ${det}`,
          `Step 3: 判定矩阵可逆性：${det !== 0 ? `det(A) = ${det} ≠ 0，满秩可逆！` : `det(A) = 0，奇异降秩！`}`,
          `喵呜~ 矩阵啃完了，Token 味道真不错！`
        ].join('\n');
        return {
          tier: 2,
          tierName: '饿了·正餐',
          title,
          content: body,
          promptTokens: randInt(54, 84),
          completionTokens: randInt(230, 380),
          fullnessGain: 30
        };
      }
      const p = randInt(2, 5);
      const q = randInt(2, 6);
      const title = `分部积分：∫ x·e^(${p}x) dx + 极值分析`;
      const body = [
        `[星辰正餐 · Tier 2 微积分猫粮]`,
        `计算不定积分 J = ∫ x·e^{${p}x} dx 并分析 f(x) = x·e^{-${q}x} 的驻点：`,
        ``,
        `Step 1: 令 u = x, dv = e^{${p}x} dx => du = dx, v = (1/${p})e^{${p}x}`,
        `Step 2: 应用分部积分公式 ∫ u dv = uv - ∫ v du：`,
        `  J = (x/${p})e^{${p}x} - (1/${p})∫ e^{${p}x} dx`,
        `    = (x/${p} - 1/${p * p})e^{${p}x} + C`,
        `Step 3: 求 f(x) = x·e^{-${q}x} 一阶导数与二阶导数：`,
        `  f'(x) = (1 - ${q}x)e^{-${q}x} = 0  ==>  驻点 x* = 1/${q} = ${(1 / q).toFixed(4)}`,
        `  f''(x*) = -${q}·e^{-1} < 0  ==>  局部极大值 f(x*) = ${(1 / (q * Math.E)).toFixed(5)}`,
        `呜哇~ 喝下一大口指数函数汤，饱了一点喵！`
      ].join('\n');
      return {
        tier: 2,
        tierName: '饿了·正餐',
        title,
        content: body,
        promptTokens: randInt(52, 82),
        completionTokens: randInt(240, 390),
        fullnessGain: 29
      };
    }

    // Tier 3: STARVING MATH FRENZY!! Massive elaborate derivations burning 900 - 2200 tokens!
    const kind = randInt(1, 3);
    if (kind === 1) {
      const lam = randInt(2, 5);
      const terms = [];
      let fact = 1;
      for (let k = 0; k <= 9; k++) {
        if (k > 0) fact *= k;
        const coeff = Math.pow(lam, k);
        terms.push(`  k=${k}: (-1)^${k} · (${lam}^${k} / ${k}!) · x^${2 * k} = ${k % 2 === 0 ? '+' : '-'}(${coeff}/${fact}) x^${2 * k}`);
      }
      const title = `狂暴高数宴：高斯核 e^(-${lam}x²) 十阶泰勒展开 + 傅里叶变换 + 误差界`;
      const body = [
        `🔥 [饿疯狂暴模式 · Tier 3 超级高数自助餐]`,
        `喵呜呜呜！！饿到眼前全是红金色螺旋星星了！我要一口气吞掉整套泛函与级数大餐！！`,
        ``,
        `═══ Part I. 十阶麦克劳林级数逐项展开 ═══`,
        `目标函数：g(x) = exp(-${lam}x²)，展开中心 x₀ = 0：`,
        ...terms,
        `拉格朗日余项界：|R₁₀(x)| ≤ (${Math.pow(lam, 10)} / 10!) · |x|²⁰`,
        ``,
        `═══ Part II. 全实轴高斯积分（极坐标变换严格证明） ═══`,
        `记 I = ∫_{-∞}^{+∞} exp(-${lam}x²) dx`,
        `构造二重积分平方：`,
        `  I² = ∬_{ℝ²} exp(-${lam}(x² + y²)) dx dy`,
        `切换到极坐标 (r, θ)，雅可比行列式 J = r：`,
        `  I² = ∫_{0}^{2π} dθ ∫_{0}^{∞} exp(-${lam}r²) · r dr`,
        `     = 2π · [ -(1 / ${2 * lam}) exp(-${lam}r²) ]_{0}^{∞}`,
        `     = 2π / ${2 * lam} = π / ${lam}`,
        `取正平方根：I = √(π / ${lam}) ≈ ${Math.sqrt(Math.PI / lam).toFixed(8)}`,
        ``,
        `═══ Part III. 连续傅里叶变换 F{g}(ω) 与帕塞瓦尔恒等式验证 ═══`,
        `  ĝ(ω) = ∫_{-∞}^{+∞} exp(-${lam}x² - iωx) dx`,
        `配方：-${lam}x² - iωx = -${lam}(x + iω/${2 * lam})² - ω²/${4 * lam}`,
        `由柯西积分定理平移围道至实轴：`,
        `  ĝ(ω) = √(π / ${lam}) · exp(-ω² / ${4 * lam})`,
        `检验 L² 能量守恒（Parseval）：`,
        `  ∫ |g(x)|² dx = √(π / ${2 * lam}) ≈ ${Math.sqrt(Math.PI / (2 * lam)).toFixed(7)}`,
        `  (1/2π) ∫ |ĝ(ω)|² dω = (1/2π) · (π/${lam}) · √(${2 * lam}π) = √(π / ${2 * lam}) ✓`,
        ``,
        `═══ Part IV. 蒙特卡洛 & 厄米多项式正交性附餐 ═══`,
        `  H₀(z)=1, H₁(z)=2z, H₂(z)=4z²-2, H₃(z)=8z³-12z, H₄(z)=16z⁴-48z²+12`,
        `  权函数 w(z)=exp(-z²) 下 ⟨H_m, H_n⟩ = √π · 2^n · n! · δ_{mn}`,
        `  当 n=4 时，范数平方 = √π · 16 · 24 = 384√π ≈ ${(384 * Math.sqrt(Math.PI)).toFixed(6)}`,
        ``,
        `嗝——！！一口气炫完微积分 + 傅里叶 + 正交多项式全家桶！Token 能量暴涨回来啦喵！！✦✦✦`
      ].join('\n');
      return {
        tier: 3,
        tierName: '饿疯·爆算 Token',
        title,
        content: body,
        promptTokens: randInt(140, 220),
        completionTokens: randInt(980, 1780),
        fullnessGain: 46
      };
    }

    if (kind === 2) {
      const a = randInt(2, 5);
      const b = randInt(1, 4);
      const tr = a * 2 + b * 2;
      const title = `狂暴线代宴：对称矩阵谱分解 + 特征值轨迹 + 矩阵指数 exp(tA)`;
      const body = [
        `🔥 [饿疯狂暴模式 · Tier 3 高维线性代数自助餐]`,
        `嗷呜！！肚子饿扁了！必须靠谱分解、凯莱-哈密顿定理和矩阵指数填饱肚子！！`,
        ``,
        `═══ Part I. 构造 4×4 块对角哈密顿矩阵 H ═══`,
        `  H = diag( B₁, B₂ )，其中：`,
        `  B₁ = [ ${a}   ${b} ]      B₂ = [ ${a + 1}   1 ]`,
        `       [ ${b}   ${a} ]           [ 1   ${a + 1} ]`,
        `迹 Tr(H) = ${a}+${a}+${a + 1}+${a + 1} = ${4 * a + 2}，对称实矩阵必可正交对角化 (H = QΛQᵀ)！`,
        ``,
        `═══ Part II. 特征多项式 p(λ) = det(λI - H) 与全部特征值 ═══`,
        `  det(λI - B₁) = (λ - ${a})² - ${b}² = (λ - ${a + b})(λ - ${a - b})`,
        `  det(λI - B₂) = (λ - ${a + 1})² - 1 = (λ - ${a + 2})(λ - ${a})`,
        `故特征谱 Spectrum(H) = { λ₁=${a + b}, λ₂=${a - b}, λ₃=${a + 2}, λ₄=${a} }`,
        `行列式验证：det(H) = (${a + b})(${a - b})(${a + 2})(${a}) = ${(a + b) * (a - b) * (a + 2) * a}`,
        `谱半径 ρ(H) = max|λ_i| = ${Math.max(a + b, a + 2)}，Frobenius 范数 ‖H‖_F = √${2 * a * a + 2 * b * b + 2 * (a + 1) * (a + 1) + 2} ≈ ${Math.sqrt(2 * a * a + 2 * b * b + 2 * (a + 1) * (a + 1) + 2).toFixed(6)}`,
        ``,
        `═══ Part III. 单位正交特征基 Q 与投影算子分解 ═══`,
        `  q₁ = (1/√2)[1,  1, 0, 0]ᵀ,   q₂ = (1/√2)[1, -1, 0, 0]ᵀ`,
        `  q₃ = (1/√2)[0,  0, 1, 1]ᵀ,   q₄ = (1/√2)[0,  0, 1, -1]ᵀ`,
        `验证 QᵀQ = I₄ 且 ∑_{k=1}^{4} q_k q_kᵀ = I₄，满足完备性关系！`,
        ``,
        `═══ Part IV. 矩阵指数演化算子 U(t) = exp(tH) 闭式解 ═══`,
        `  exp(tB₁) = e^{${a}t} · [ cosh(${b}t)   sinh(${b}t) ]`,
        `                         [ sinh(${b}t)   cosh(${b}t) ]`,
        `  exp(tB₂) = e^{${a + 1}t} · [ cosh(t)   sinh(t) ]`,
        `                             [ sinh(t)   cosh(t) ]`,
        `在 t = 0.5 处检验：Tr(exp(0.5H)) = ${(Math.exp(0.5 * (a + b)) + Math.exp(0.5 * (a - b)) + Math.exp(0.5 * (a + 2)) + Math.exp(0.5 * a)).toFixed(6)}`,
        `同步核对凯莱-哈密顿零化多项式：p(H) = O₄ₓ₄ ✓`,
        ``,
        `呼哈——！！整整一个四维希尔伯特空间吃下肚，好满足喵！(╯✧▽✧)╯✦`
      ].join('\n');
      return {
        tier: 3,
        tierName: '饿疯·爆算 Token',
        title,
        content: body,
        promptTokens: randInt(150, 240),
        completionTokens: randInt(1080, 1960),
        fullnessGain: 48
      };
    }

    const sMax = randInt(8, 12);
    let partial2 = 0;
    const zetaRows = [];
    for (let n = 1; n <= sMax; n++) {
      partial2 += 1 / (n * n);
      zetaRows.push(`  N=${String(n).padStart(2, ' ')}: S_N = ${partial2.toFixed(8)}  |  距离 π²/6 误差 = ${(Math.PI * Math.PI / 6 - partial2).toFixed(8)}`);
    }
    const title = `狂暴数论宴：巴塞尔问题 ζ(2)=π²/6 + 欧拉乘积 + 傅里叶级数证明`;
    const body = [
      `🔥 [饿疯狂暴模式 · Tier 3 黎曼级数狂吃 Token]`,
      `太饿了太饿了！！小猫发动禁术：直接手推黎曼 ζ(2) 与欧拉乘积公式！！`,
      ``,
      `═══ Part I. 傅里叶级数展开法（f(x) = x² on [-π, π]） ═══`,
      `由于 f(x)=x² 为偶函数，所有正弦系数 b_n = 0：`,
      `  a₀ = (1/π) ∫_{-π}^{π} x² dx = 2π² / 3`,
      `  a_n = (2/π) ∫_{0}^{π} x² cos(nx) dx = (-1)^n · (4 / n²)`,
      `故 x² = π²/3 + 4 ∑_{n=1}^{∞} [ (-1)^n / n² ] cos(nx)`,
      `代入端点 x = π（cos(nπ) = (-1)^n，故 (-1)^n·(-1)^n = 1）：`,
      `  π² = π²/3 + 4 ∑_{n=1}^{∞} (1 / n²)  ==>  ζ(2) = ∑_{n=1}^{∞} 1/n² = π²/6 ≈ ${(Math.PI * Math.PI / 6).toFixed(10)}`,
      ``,
      `═══ Part II. 前 ${sMax} 项部分和收敛轨迹 ═══`,
      ...zetaRows,
      ``,
      `═══ Part III. 欧拉素数乘积与 ζ(4) = π⁴/90 甜点 ═══`,
      `  ζ(s) = ∏_{p prime} (1 - p^{-s})^{-1}，取前 6 个素数 {2,3,5,7,11,13} 估算：`,
      `  P₆(2) = (4/3)·(9/8)·(25/24)·(49/48)·(121/120)·(169/168) ≈ ${((4/3)*(9/8)*(25/24)*(49/48)*(121/120)*(169/168)).toFixed(7)}`,
      `  由帕塞瓦尔恒等式顺便吃掉 ζ(4)：`,
      `  (1/π) ∫_{-π}^{π} x⁴ dx = 2π⁴/5 = (a₀²/2) + ∑ a_n² = 2π⁴/9 + 16 ζ(4)`,
      `  解得 ζ(4) = π⁴ / 90 ≈ ${(Math.pow(Math.PI, 4) / 90).toFixed(10)} ✓`,
      ``,
      `喵呜~ 吃了这么多素数和圆周率，肚子圆滚滚的啦！✦✦✦`
    ].join('\n');
    return {
      tier: 3,
      tierName: '饿疯·爆算 Token',
      title,
      content: body,
      promptTokens: randInt(160, 260),
      completionTokens: randInt(1150, 2150),
      fullnessGain: 50
    };
  }

  /** Build real LLM prompts scaled strictly by hunger tier */
  function buildApiPrompt(tier) {
    if (tier === 1) {
      const a = randInt(17, 68);
      const b = randInt(13, 47);
      const c = randInt(29, 250);
      return {
        tier: 1,
        tierName: '微饿·轻食',
        title: `轻食算术：${a} × ${b} + ${c}`,
        fullnessGain: 20,
        maxOutputTokens: 160,
        system: '你是可爱的 Gemini 星夜小猫桌宠，现在只是有点微饿。请用简洁的 3~4 行步骤算出答案，结尾加一句可爱喵呜。',
        user: `帮我算一下：${a} × ${b} + ${c} = ?`
      };
    }
    if (tier === 2) {
      const a = randInt(2, 6);
      const b = randInt(2, 7);
      const up = randInt(2, 4);
      const prompts = [
        {
          title: `定积分正餐：∫₀^${up} (${a}x² + ${b}x + 1) dx`,
          user: `请完整分步计算定积分 ∫_0^${up} (${a}x² + ${b}x + 1) dx，先求原函数，再代入上下限，并用辛普森数值法复核，最后用可爱小猫口吻点评。`
        },
        {
          title: `线性代数：求 3×3 矩阵行列式与逆矩阵思路`,
          user: `设矩阵 A = [[${a}, 1, 2], [0, ${b}, -1], [1, 2, ${up}]]，请分步用拉普拉斯展开求 det(A)，再给出伴随矩阵前两项的计算步骤，最后可爱地喵一声。`
        }
      ];
      const chosen = pick(prompts);
      return {
        tier: 2,
        tierName: '饿了·正餐',
        title: chosen.title,
        fullnessGain: 32,
        maxOutputTokens: 520,
        system: '你是把 Token 当猫粮的 Gemini 星夜小猫，现在肚子饿了，需要中等长度的完整数学推导来填饱肚子。请给出清晰的步骤。',
        user: chosen.user
      };
    }

    // Tier 3: Very Hungry -> Complex multi-part math problem to legitimately burn a rich meal of tokens!
    const lam = randInt(2, 5);
    const prompts = [
      {
        title: `狂暴高数宴：e^(-${lam}x²) 泰勒展开 + 高斯积分 + 傅里叶变换`,
        user: `我现在超级饿！请为我进行一次非常详尽的多步高数推导：
1) 将 f(x) = exp(-${lam}x²) 在 x=0 处展开到 8 阶麦克劳林级数，并逐项写出系数和拉格朗日余项；
2) 用极坐标法严格证明全实轴积分 ∫_{-∞}^{∞} exp(-${lam}x²) dx = √(π/${lam})；
3) 推导其连续傅里叶变换，并利用 Parseval 恒等式交叉验证能量守恒；
4) 给出一个具体的数值近似检验表（x=0.2, 0.5, 1.0）。
全程保持清晰严谨，结尾用吃饱的星夜小猫语气欢呼。`
      },
      {
        title: `狂暴数论与分析宴：ζ(2)=π²/6 双证明 + 欧拉乘积 + 数值收敛`,
        user: `我现在饿疯了需要大吃特吃高数猫粮！请给出详尽推导：
1) 用 f(x)=x² 在 [-π, π] 上的傅里叶级数完整推导巴塞尔问题 ζ(2) = π²/6；
2) 用帕塞瓦尔恒等式顺便推导 ζ(4) = π⁴/90；
3) 写出前 8 项部分和的逐步累加数值估算与误差；
4) 说明黎曼 ζ(s) 与素数欧拉乘积的联系。
结尾用吃撑了的可爱小猫语气撒个娇！`
      }
    ];
    const chosen = pick(prompts);
    return {
      tier: 3,
      tierName: '饿疯·爆算 Token',
      title: chosen.title,
      fullnessGain: 48,
      maxOutputTokens: 1600,
      system: '你是把 Token 当猫粮的 Gemini 星夜小猫，现在饿疯了！请用详尽、严谨、分章节的多步数学推导来大口消耗 Token 填饱肚子，每一步都写清楚过程。',
      user: chosen.user
    };
  }

  global.GeminiPet = global.GeminiPet || {};
  global.GeminiPet.MathBank = {
    generateSimMeal,
    buildApiPrompt,
    estimateTokens
  };
})(window);
