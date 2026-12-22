/* Dual-Mode Token Cat Food Engine (Local Simulation / Google Gemini API / Ollama & OpenAI-Compatible) */
(function (global) {
  'use strict';

  const STORAGE_KEY_CFG = 'gemini_cat_pet_config_v1';
  const STORAGE_KEY_LEDGER = 'gemini_cat_pet_ledger_v1';

  const DEFAULT_CONFIG = {
    mode: 'sim', // 'sim' | 'gemini' | 'openai'
    simPoolTotal: 100000,
    geminiKey: '',
    geminiModel: 'gemini-2.5-flash',
    geminiBase: 'https://generativelanguage.googleapis.com',
    openaiBase: 'http://localhost:11434/v1',
    openaiModel: 'qwen2.5:7b',
    openaiKey: '',
    dailyCap: 30000,
    autoEat: 'on',
    frozen: false
  };

  function getTodayKey() {
    const d = new Date();
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }

  class TokenEngine {
    constructor() {
      this.config = this.loadConfig();
      this.ledger = this.loadLedger();
      this.sessionTokens = 0;
      this.sessionMeals = 0;
      this.recentBurns = []; // { ts, tokens } for rolling tok/min
      this.isEating = false;
      this.activeAbort = null;
      this.simTimer = null;
      this.listeners = {};
    }

    on(event, fn) {
      if (!this.listeners[event]) this.listeners[event] = [];
      this.listeners[event].push(fn);
    }

    emit(event, payload) {
      const list = this.listeners[event] || [];
      for (const fn of list) fn(payload);
    }

    loadConfig() {
      try {
        const raw = localStorage.getItem(STORAGE_KEY_CFG);
        if (!raw) return { ...DEFAULT_CONFIG };
        return { ...DEFAULT_CONFIG, ...JSON.parse(raw) };
      } catch {
        return { ...DEFAULT_CONFIG };
      }
    }

    saveConfig(patch) {
      this.config = { ...this.config, ...patch };
      try {
        localStorage.setItem(STORAGE_KEY_CFG, JSON.stringify(this.config));
      } catch {}
      this.emit('configChange', this.config);
    }

    loadLedger() {
      const today = getTodayKey();
      const empty = { date: today, dailyTokens: 0, simConsumed: 0, meals: [] };
      try {
        const raw = localStorage.getItem(STORAGE_KEY_LEDGER);
        if (!raw) return empty;
        const parsed = JSON.parse(raw);
        if (parsed.date !== today) {
          return { date: today, dailyTokens: 0, simConsumed: parsed.simConsumed || 0, meals: [] };
        }
        return { ...empty, ...parsed };
      } catch {
        return empty;
      }
    }

    saveLedger() {
      try {
        localStorage.setItem(STORAGE_KEY_LEDGER, JSON.stringify(this.ledger));
      } catch {}
    }

    resetToday() {
      this.ledger.date = getTodayKey();
      this.ledger.dailyTokens = 0;
      this.ledger.meals = [];
      this.sessionTokens = 0;
      this.sessionMeals = 0;
      this.recentBurns = [];
      this.saveLedger();
      this.emit('statsChange', this.getStats());
    }

    refillSimPool(amount = 50000) {
      const next = Math.min(10000000, (Number(this.config.simPoolTotal) || 100000) + amount);
      this.saveConfig({ simPoolTotal: next });
      this.emit('statsChange', this.getStats());
      return next;
    }

    setFrozen(flag) {
      this.saveConfig({ frozen: !!flag });
      if (flag && this.isEating) {
        this.abortCurrentMeal('主人开启了停嘴锁，小猫乖乖放下笔啦～');
      }
      this.emit('statsChange', this.getStats());
    }

    abortCurrentMeal(reason = '已暂停演算') {
      if (this.activeAbort) {
        this.activeAbort.abort();
        this.activeAbort = null;
      }
      if (this.simTimer) {
        clearInterval(this.simTimer);
        this.simTimer = null;
      }
      if (this.isEating) {
        this.isEating = false;
        this.emit('mealAborted', { reason });
      }
    }

    canEat() {
      if (this.config.frozen) return { ok: false, reason: 'frozen', message: '停嘴锁已开启，小猫不能偷吃 Token' };
      if (this.isEating) return { ok: false, reason: 'busy', message: '正在啃一道数学题中' };

      const today = getTodayKey();
      if (this.ledger.date !== today) {
        this.ledger.date = today;
        this.ledger.dailyTokens = 0;
      }
      if (this.ledger.dailyTokens >= this.config.dailyCap) {
        return { ok: false, reason: 'cap', message: `已达到单日安全上限（${this.config.dailyCap.toLocaleString()} tok）` };
      }
      if (this.config.mode === 'sim' && this.ledger.simConsumed >= this.config.simPoolTotal) {
        return { ok: false, reason: 'empty_sim', message: '本地模拟猫粮碗空啦！点设置里「+ 补货 50k」即可续杯' };
      }
      return { ok: true };
    }

    getBurnRatePerMin() {
      const now = Date.now();
      this.recentBurns = this.recentBurns.filter(b => now - b.ts <= 60000);
      return this.recentBurns.reduce((acc, b) => acc + b.tokens, 0);
    }

    getStats() {
      const mode = this.config.mode;
      const cap = Math.max(1, Number(this.config.dailyCap) || 30000);
      const simTotal = Math.max(1, Number(this.config.simPoolTotal) || 100000);
      const used = mode === 'sim' ? this.ledger.simConsumed : this.ledger.dailyTokens;
      const limit = mode === 'sim' ? simTotal : cap;
      const pct = Math.min(100, Math.round((used / limit) * 100));

      return {
        mode,
        frozen: this.config.frozen,
        autoEat: this.config.autoEat === 'on',
        isEating: this.isEating,
        sessionTokens: this.sessionTokens,
        sessionMeals: this.sessionMeals,
        dailyTokens: this.ledger.dailyTokens,
        dailyCap: cap,
        simConsumed: this.ledger.simConsumed,
        simPoolTotal: simTotal,
        quotaUsed: used,
        quotaLimit: limit,
        quotaPct: pct,
        burnRate: this.getBurnRatePerMin(),
        meals: this.ledger.meals.slice(0, 12)
      };
    }

    recordTokensDelta(delta) {
      if (delta <= 0) return;
      this.sessionTokens += delta;
      this.ledger.dailyTokens += delta;
      if (this.config.mode === 'sim') {
        this.ledger.simConsumed += delta;
      }
      this.recentBurns.push({ ts: Date.now(), tokens: delta });
      this.emit('statsChange', this.getStats());
    }

    finalizeMeal(mealMeta, totalTokens, promptTokens, completionTokens, fullText) {
      this.sessionMeals += 1;
      this.ledger.meals.unshift({
        id: Date.now(),
        time: new Date().toLocaleTimeString('zh-CN', { hour: '2-digit', minute: '2-digit', second: '2-digit' }),
        tier: mealMeta.tier,
        tierName: mealMeta.tierName,
        title: mealMeta.title,
        tokens: totalTokens,
        promptTokens,
        completionTokens,
        mode: this.config.mode
      });
      if (this.ledger.meals.length > 24) this.ledger.meals.length = 24;
      this.saveLedger();
      this.isEating = false;

      this.emit('mealFinished', {
        ...mealMeta,
        totalTokens,
        promptTokens,
        completionTokens,
        text: fullText
      });
      this.emit('statsChange', this.getStats());
    }

    clearMealsLog() {
      this.ledger.meals = [];
      this.saveLedger();
      this.emit('statsChange', this.getStats());
    }

    /** Trigger a Token-consuming Math Meal scaled by tier (1=light, 2=medium, 3=starving frenzy) */
    async eatMathMeal(tier) {
      const check = this.canEat();
      if (!check.ok) {
        this.emit('eatBlocked', check);
        return null;
      }

      this.isEating = true;
      const mode = this.config.mode;

      if (mode === 'sim') {
        return this.runSimulatedMeal(tier);
      }
      if (mode === 'gemini') {
        return this.runGeminiMeal(tier);
      }
      return this.runOpenAIMeal(tier);
    }

    runSimulatedMeal(tier) {
      const meal = global.GeminiPet.MathBank.generateSimMeal(tier);
      const totalTarget = meal.promptTokens + meal.completionTokens;

      this.emit('mealStarted', {
        tier: meal.tier,
        tierName: meal.tierName,
        title: meal.title,
        mode: 'sim'
      });

      // Immediately account for prompt tokens
      this.recordTokensDelta(meal.promptTokens);

      return new Promise((resolve) => {
        let cursor = 0;
        let streamedCompletionTokens = 0;
        const text = meal.content;
        const stepChars = tier === 3 ? 16 : tier === 2 ? 10 : 6;
        const tickMs = tier === 3 ? 42 : tier === 2 ? 55 : 65;

        this.simTimer = setInterval(() => {
          cursor = Math.min(text.length, cursor + stepChars);
          const slice = text.slice(0, cursor);
          const ratio = cursor / Math.max(1, text.length);
          const targetCompNow = Math.round(meal.completionTokens * ratio);
          const delta = Math.max(0, targetCompNow - streamedCompletionTokens);
          streamedCompletionTokens = targetCompNow;

          if (delta > 0) this.recordTokensDelta(delta);

          this.emit('mealProgress', {
            tier: meal.tier,
            title: meal.title,
            text: slice,
            currentTokens: meal.promptTokens + streamedCompletionTokens
          });

          if (cursor >= text.length) {
            clearInterval(this.simTimer);
            this.simTimer = null;
            this.finalizeMeal(meal, totalTarget, meal.promptTokens, meal.completionTokens, text);
            resolve({ totalTokens: totalTarget, fullnessGain: meal.fullnessGain });
          }
        }, tickMs);
      });
    }

    async runGeminiMeal(tier) {
      const key = (this.config.geminiKey || '').trim();
      if (!key) {
        this.isEating = false;
        this.emit('mealError', { message: '尚未填写 Gemini API Key，请点击右上角 ⚙ 配置或切回本地模拟模式。' });
        return null;
      }

      const spec = global.GeminiPet.MathBank.buildApiPrompt(tier);
      const model = (this.config.geminiModel || 'gemini-2.5-flash').trim();
      const base = (this.config.geminiBase || 'https://generativelanguage.googleapis.com').replace(/\/+$/, '');
      const url = `${base}/v1beta/models/${encodeURIComponent(model)}:generateContent?key=${encodeURIComponent(key)}`;

      this.emit('mealStarted', { tier: spec.tier, tierName: spec.tierName, title: spec.title, mode: 'gemini' });
      this.emit('mealProgress', {
        tier: spec.tier,
        title: spec.title,
        text: `✦ 正在向 Gemini (${model}) 点单并等待数学演算...\n题目：${spec.title}`,
        currentTokens: 0
      });

      const controller = new AbortController();
      this.activeAbort = controller;

      try {
        const resp = await fetch(url, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          signal: controller.signal,
          body: JSON.stringify({
            systemInstruction: { parts: [{ text: spec.system }] },
            contents: [{ role: 'user', parts: [{ text: spec.user }] }],
            generationConfig: {
              temperature: 0.7,
              maxOutputTokens: spec.maxOutputTokens
            }
          })
        });

        const data = await resp.json();
        if (!resp.ok) {
          throw new Error(data?.error?.message || `HTTP ${resp.status}`);
        }

        const outText = (data?.candidates?.[0]?.content?.parts || [])
          .map(p => p.text || '')
          .join('')
          .trim() || '(模型返回为空)';

        const usage = data.usageMetadata || {};
        const promptTok = usage.promptTokenCount || global.GeminiPet.MathBank.estimateTokens(spec.user + spec.system);
        const compTok = usage.candidatesTokenCount || global.GeminiPet.MathBank.estimateTokens(outText);
        const totalTok = usage.totalTokenCount || (promptTok + compTok);

        this.activeAbort = null;
        await this.revealTextAndFinish(spec, outText, promptTok, compTok, totalTok);
        return { totalTokens: totalTok, fullnessGain: spec.fullnessGain };
      } catch (err) {
        this.activeAbort = null;
        if (err.name === 'AbortError') return null;
        this.isEating = false;
        this.emit('mealError', { message: `Gemini API 调用失败：${err.message}` });
        return null;
      }
    }

    async runOpenAIMeal(tier) {
      const base = (this.config.openaiBase || 'http://localhost:11434/v1').replace(/\/+$/, '');
      const model = (this.config.openaiModel || 'qwen2.5:7b').trim();
      const key = (this.config.openaiKey || '').trim();
      const spec = global.GeminiPet.MathBank.buildApiPrompt(tier);
      const url = `${base}/chat/completions`;

      this.emit('mealStarted', { tier: spec.tier, tierName: spec.tierName, title: spec.title, mode: 'openai' });
      this.emit('mealProgress', {
        tier: spec.tier,
        title: spec.title,
        text: `✦ 正在向 ${model} (${base}) 点单数学猫粮...\n题目：${spec.title}`,
        currentTokens: 0
      });

      const controller = new AbortController();
      this.activeAbort = controller;

      const headers = { 'Content-Type': 'application/json' };
      if (key) headers['Authorization'] = `Bearer ${key}`;

      try {
        const resp = await fetch(url, {
          method: 'POST',
          headers,
          signal: controller.signal,
          body: JSON.stringify({
            model,
            messages: [
              { role: 'system', content: spec.system },
              { role: 'user', content: spec.user }
            ],
            max_tokens: spec.maxOutputTokens,
            temperature: 0.7
          })
        });

        const data = await resp.json();
        if (!resp.ok) {
          throw new Error(data?.error?.message || `HTTP ${resp.status}`);
        }

        const outText = data?.choices?.[0]?.message?.content?.trim() || '(模型返回为空)';
        const usage = data.usage || {};
        const promptTok = usage.prompt_tokens || global.GeminiPet.MathBank.estimateTokens(spec.user + spec.system);
        const compTok = usage.completion_tokens || global.GeminiPet.MathBank.estimateTokens(outText);
        const totalTok = usage.total_tokens || (promptTok + compTok);

        this.activeAbort = null;
        await this.revealTextAndFinish(spec, outText, promptTok, compTok, totalTok);
        return { totalTokens: totalTok, fullnessGain: spec.fullnessGain };
      } catch (err) {
        this.activeAbort = null;
        if (err.name === 'AbortError') return null;
        this.isEating = false;
        this.emit('mealError', { message: `接口调用失败：${err.message}（若连接本地 Ollama 请确认已启动并设置 OLLAMA_ORIGINS=*）` });
        return null;
      }
    }

    /** Smoothly reveal API math response in scratchpad while ticking real usage tokens */
    revealTextAndFinish(spec, outText, promptTok, compTok, totalTok) {
      this.recordTokensDelta(promptTok);
      return new Promise((resolve) => {
        let cursor = 0;
        let creditedComp = 0;
        const step = Math.max(12, Math.ceil(outText.length / 45));
        this.simTimer = setInterval(() => {
          cursor = Math.min(outText.length, cursor + step);
          const ratio = cursor / Math.max(1, outText.length);
          const targetComp = Math.round((totalTok - promptTok) * ratio);
          const delta = Math.max(0, targetComp - creditedComp);
          creditedComp = targetComp;
          if (delta > 0) this.recordTokensDelta(delta);

          this.emit('mealProgress', {
            tier: spec.tier,
            title: spec.title,
            text: outText.slice(0, cursor),
            currentTokens: promptTok + creditedComp
          });

          if (cursor >= outText.length) {
            clearInterval(this.simTimer);
            this.simTimer = null;
            this.finalizeMeal(spec, totalTok, promptTok, compTok, outText);
            resolve();
          }
        }, 36);
      });
    }

    /** Quick connectivity test from Settings Modal */
    async testConnection(draftConfig) {
      if (draftConfig.mode === 'sim') {
        return { ok: true, message: `本地安全模拟池已就绪！当前猫粮容量 ${Number(draftConfig.simPoolTotal).toLocaleString()} tokens，完全零花费。` };
      }
      if (draftConfig.mode === 'gemini') {
        const key = (draftConfig.geminiKey || '').trim();
        if (!key) return { ok: false, message: '请先填写 Gemini API Key。' };
        const model = (draftConfig.geminiModel || 'gemini-2.5-flash').trim();
        const base = (draftConfig.geminiBase || 'https://generativelanguage.googleapis.com').replace(/\/+$/, '');
        const url = `${base}/v1beta/models/${encodeURIComponent(model)}:generateContent?key=${encodeURIComponent(key)}`;
        try {
          const resp = await fetch(url, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
              contents: [{ role: 'user', parts: [{ text: '计算 2+3=？只回复数字和喵字' }] }],
              generationConfig: { maxOutputTokens: 20 }
            })
          });
          const data = await resp.json();
          if (!resp.ok) throw new Error(data?.error?.message || `HTTP ${resp.status}`);
          const tok = data?.usageMetadata?.totalTokenCount || '?';
          const reply = data?.candidates?.[0]?.content?.parts?.[0]?.text?.trim() || 'OK';
          return { ok: true, message: `连接 Gemini 成功！回复「${reply}」（测试消耗 ${tok} tokens）` };
        } catch (err) {
          return { ok: false, message: `连接失败：${err.message}` };
        }
      }

      // OpenAI-compatible / Ollama
      const base = (draftConfig.openaiBase || 'http://localhost:11434/v1').replace(/\/+$/, '');
      const model = (draftConfig.openaiModel || 'qwen2.5:7b').trim();
      const key = (draftConfig.openaiKey || '').trim();
      const headers = { 'Content-Type': 'application/json' };
      if (key) headers['Authorization'] = `Bearer ${key}`;
      try {
        const resp = await fetch(`${base}/chat/completions`, {
          method: 'POST',
          headers,
          body: JSON.stringify({
            model,
            messages: [{ role: 'user', content: '2+3=? 只回答数字和喵' }],
            max_tokens: 20
          })
        });
        const data = await resp.json();
        if (!resp.ok) throw new Error(data?.error?.message || `HTTP ${resp.status}`);
        const reply = data?.choices?.[0]?.message?.content?.trim() || 'OK';
        const tok = data?.usage?.total_tokens || '?';
        return { ok: true, message: `连接成功！模型回复「${reply}」（消耗 ${tok} tokens）` };
      } catch (err) {
        return { ok: false, message: `连接失败：${err.message}（若是本地 Ollama，请确认已设置 OLLAMA_ORIGINS=*）` };
      }
    }
  }

  global.GeminiPet = global.GeminiPet || {};
  global.GeminiPet.TokenEngine = new TokenEngine();
})(window);
