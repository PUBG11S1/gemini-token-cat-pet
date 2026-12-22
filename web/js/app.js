/* Main UI Controller, Starfield Canvas, Scratchpad & Settings Modal */
(function (global) {
  'use strict';

  const { Sound, TokenEngine, PetEngine, STICKERS } = global.GeminiPet;

  const $ = (id) => document.getElementById(id);

  // ==================== Twinkling Celestial Starfield ====================
  function initStarfield() {
    const canvas = $('starfield-canvas');
    const ctx = canvas.getContext('2d');
    let stars = [];
    let w = 0;
    let h = 0;

    function resize() {
      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      w = window.innerWidth;
      h = window.innerHeight;
      canvas.width = w * dpr;
      canvas.height = h * dpr;
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);

      const count = Math.min(130, Math.floor((w * h) / 11500));
      stars = Array.from({ length: count }, () => ({
        x: Math.random() * w,
        y: Math.random() * h,
        r: Math.random() * 1.6 + 0.4,
        phase: Math.random() * Math.PI * 2,
        speed: 0.4 + Math.random() * 1.4,
        hue: Math.random() < 0.25 ? '#ffd166' : Math.random() < 0.5 ? '#ff85b3' : '#d8ccff',
        isFourPoint: Math.random() < 0.14
      }));
    }

    function drawFourPointStar(x, y, size, alpha, color) {
      ctx.save();
      ctx.translate(x, y);
      ctx.globalAlpha = alpha;
      ctx.fillStyle = color;
      ctx.beginPath();
      ctx.moveTo(0, -size);
      ctx.quadraticCurveTo(0, 0, size, 0);
      ctx.quadraticCurveTo(0, 0, 0, size);
      ctx.quadraticCurveTo(0, 0, -size, 0);
      ctx.quadraticCurveTo(0, 0, 0, -size);
      ctx.fill();
      ctx.restore();
    }

    function render(t) {
      ctx.clearRect(0, 0, w, h);
      const sec = t / 1000;
      for (const s of stars) {
        const alpha = 0.2 + 0.65 * (0.5 + 0.5 * Math.sin(sec * s.speed + s.phase));
        if (s.isFourPoint) {
          drawFourPointStar(s.x, s.y, s.r * 3.2, alpha, s.hue);
        } else {
          ctx.globalAlpha = alpha;
          ctx.fillStyle = s.hue;
          ctx.beginPath();
          ctx.arc(s.x, s.y, s.r, 0, Math.PI * 2);
          ctx.fill();
        }
      }
      ctx.globalAlpha = 1;
      requestAnimationFrame(render);
    }

    window.addEventListener('resize', resize);
    resize();
    requestAnimationFrame(render);
  }

  // ==================== Particle System ====================
  function spawnParticle(kind, text, cx, cy) {
    const layer = $('particles-layer');
    const el = document.createElement('span');
    el.className = `fx-particle ${
      kind === 'heart' ? 'fx-heart'
      : kind === 'star' ? 'fx-star'
      : kind === 'token' ? 'fx-token-pop'
      : 'fx-math'
    }`;
    el.textContent = text;
    const jitterX = (Math.random() - 0.5) * 110;
    const jitterY = (Math.random() - 0.5) * 40;
    el.style.left = `${cx + jitterX}px`;
    el.style.top = `${cy + jitterY}px`;
    el.style.setProperty('--dx1', `${(Math.random() - 0.5) * 28}px`);
    el.style.setProperty('--dx2', `${(Math.random() - 0.5) * 68}px`);
    el.style.setProperty('--dy', `${-68 - Math.random() * 52}px`);
    layer.appendChild(el);
    setTimeout(() => el.remove(), 1200);
  }

  // ==================== Bubble Controller ====================
  let bubbleTimer = null;
  function showBubble(text, durationMs = 3600, isMath = false) {
    const bubble = $('pet-bubble');
    const span = $('pet-bubble-text');
    span.textContent = text;
    bubble.classList.remove('hidden', 'bubble-math');
    if (isMath) bubble.classList.add('bubble-math');
    // Restart pop animation cleanly
    bubble.style.animation = 'none';
    void bubble.offsetWidth;
    bubble.style.animation = '';

    clearTimeout(bubbleTimer);
    bubbleTimer = setTimeout(() => {
      bubble.classList.add('hidden');
    }, durationMs);
  }

  // ==================== Init App ====================
  function bootstrap() {
    initStarfield();

    const petActor = $('pet-actor');
    const petSprite = $('pet-sprite');
    const petStateDot = $('pet-state-dot');
    const petStateLabel = $('pet-state-label');
    const hudStatePill = $('hud-state-pill');

    // Build Sticker Expression Dock
    const dockList = $('sticker-dock-list');
    const dockButtons = {};
    Object.entries(STICKERS).forEach(([key, info]) => {
      const btn = document.createElement('button');
      btn.className = 'dock-item';
      btn.dataset.state = key;
      btn.dataset.tip = info.label;
      btn.setAttribute('aria-label', `预览状态：${info.label}`);
      btn.innerHTML = `<img src="${info.file}" alt="${info.label}" />`;
      btn.addEventListener('click', () => pet.triggerStickerDemo(key));
      dockList.appendChild(btn);
      dockButtons[key] = btn;
    });

    // Instantiate Pet Engine
    const pet = new PetEngine(TokenEngine, Sound, {
      onPosition(x, y) {
        petActor.style.transform = `translate3d(${Math.round(x)}px, ${Math.round(y)}px, 0)`;
      },
      onState(stateKey, meta) {
        petActor.className = `pet-actor state-${stateKey}${pet.isDragging ? ' is-dragging' : ''}`;
        if (petSprite.getAttribute('src') !== meta.file) {
          petSprite.setAttribute('src', meta.file);
        }
        petStateDot.style.background = meta.dot;
        petStateDot.style.color = meta.dot;
        petStateLabel.textContent = meta.label;

        hudStatePill.className = `state-pill pill-${stateKey}`;
        hudStatePill.textContent = meta.label;

        Object.entries(dockButtons).forEach(([k, btn]) => {
          btn.classList.toggle('active', k === stateKey);
        });
      },
      onVitals(v) {
        $('val-fullness').textContent = `${v.fullness}%`;
        $('bar-fullness').style.width = `${v.fullness}%`;
        $('val-mood').textContent = `${v.mood}%`;
        $('bar-mood').style.width = `${v.mood}%`;
        $('val-energy').textContent = `${v.energy}%`;
        $('bar-energy').style.width = `${v.energy}%`;
        $('val-pet-count').textContent = v.petCount;

        // Minimal bar sync
        $('mini-fullness').textContent = `${v.fullness}%`;
        $('mini-mood').textContent = `${v.mood}%`;

        updateBurnRuleHint(v);
      },
      onBubble: showBubble,
      onParticle: spawnParticle,
      onPetPop() {
        petActor.classList.add('pet-pop');
        setTimeout(() => petActor.classList.remove('pet-pop'), 180);
      }
    });

    // ==================== Pet Pointer Interactions (Stroke to Pet + Drag to Move) ====================
    let pointerDown = false;
    let dragMoved = false;
    let downX = 0;
    let downY = 0;
    let offsetX = 0;
    let offsetY = 0;
    let lastHoverX = null;
    let lastHoverY = null;

    window.addEventListener('pointermove', (e) => {
      pet.setMouse(e.clientX, e.clientY);
      if (pointerDown) {
        const dist = Math.hypot(e.clientX - downX, e.clientY - downY);
        if (!dragMoved && dist > 8) {
          dragMoved = true;
          petActor.classList.add('is-dragging');
          pet.startDrag();
        }
        if (dragMoved) {
          pet.dragTo(e.clientX - offsetX, e.clientY - offsetY);
        }
      }
    });

    petActor.addEventListener('pointerdown', (e) => {
      if (e.button !== 0) return;
      Sound.ensureContext();
      pointerDown = true;
      dragMoved = false;
      downX = e.clientX;
      downY = e.clientY;
      offsetX = e.clientX - pet.x;
      offsetY = e.clientY - pet.y;
      petActor.setPointerCapture(e.pointerId);
    });

    petActor.addEventListener('pointerup', (e) => {
      if (!pointerDown) return;
      pointerDown = false;
      try { petActor.releasePointerCapture(e.pointerId); } catch {}
      if (dragMoved) {
        petActor.classList.remove('is-dragging');
        pet.endDrag();
      } else {
        // Quick click = affectionate headpat!
        pet.petStroke(20, true);
      }
    });

    // Hover stroking over the cat pets her smoothly!
    petActor.addEventListener('pointerenter', (e) => {
      petActor.classList.add('is-petting');
      lastHoverX = e.clientX;
      lastHoverY = e.clientY;
    });

    petActor.addEventListener('pointerleave', () => {
      petActor.classList.remove('is-petting');
      lastHoverX = null;
      lastHoverY = null;
    });

    petActor.addEventListener('pointermove', (e) => {
      if (pointerDown) return;
      if (lastHoverX !== null) {
        const moveDist = Math.hypot(e.clientX - lastHoverX, e.clientY - lastHoverY);
        if (moveDist > 2 && moveDist < 90) {
          pet.petStroke(moveDist * 0.28, false);
        }
      }
      lastHoverX = e.clientX;
      lastHoverY = e.clientY;
    });

    // Keyboard accessibility (Space/Enter to pet)
    petActor.addEventListener('keydown', (e) => {
      if (e.key === 'Enter' || e.key === ' ') {
        e.preventDefault();
        pet.petStroke(20, true);
      }
    });

    // ==================== Token Stats & Scratchpad Sync ====================
    function updateBurnRuleHint(v) {
      const stats = TokenEngine.getStats();
      const hintEl = $('burn-rule-hint');
      const dot = hintEl.querySelector('.rule-dot');
      const text = $('burn-rule-text');

      if (stats.frozen) {
        dot.className = 'rule-dot frozen';
        text.textContent = '停嘴锁已生效 · 禁止消耗任何 Token';
      } else if (stats.isEating) {
        dot.className = 'rule-dot hot';
        text.textContent = v.fullness < 45 ? '饿疯狂算中 · 高复杂度 Token 消耗！' : '正在啃算术题补充猫粮...';
      } else if (v.fullness >= 72) {
        dot.className = 'rule-dot safe';
        text.textContent = '饱饱开心 · 当前零 Token 消耗陪伴中';
      } else if (v.fullness >= 40) {
        dot.className = 'rule-dot warm';
        text.textContent = '有点小饿 · 将啃轻食算术题垫肚子';
      } else {
        dot.className = 'rule-dot hot';
        text.textContent = '超级饥饿 · 即将爆算高数狂吃 Token！';
      }
    }

    function renderTokenStats(stats) {
      $('val-session-tokens').textContent = stats.sessionTokens.toLocaleString();
      $('mini-tokens').textContent = stats.sessionTokens.toLocaleString();
      $('val-daily-tokens').textContent = stats.dailyTokens.toLocaleString();
      $('val-burn-rate').textContent = `${stats.burnRate.toLocaleString()} /m`;
      $('val-meals-count').textContent = `${stats.sessionMeals} 题`;

      // Quota ring & bar
      const circumference = 2 * Math.PI * 26; // 163.36
      const offset = circumference * (1 - stats.quotaPct / 100);
      $('quota-ring-progress').style.strokeDashoffset = offset.toFixed(2);
      $('quota-ring-progress').style.stroke = stats.quotaPct > 85 ? '#ff4d8d' : stats.quotaPct > 55 ? '#ffc857' : '#a78bfa';
      $('val-quota-pct').textContent = `${stats.quotaPct}%`;
      $('bar-quota').style.width = `${stats.quotaPct}%`;

      $('quota-pool-label').textContent = stats.mode === 'sim' ? '本地模拟猫粮池已用' : '今日安全额度已用';
      $('val-quota-fraction').textContent = `${stats.quotaUsed.toLocaleString()} / ${stats.quotaLimit.toLocaleString()}`;

      // Mode badge
      const badge = $('btn-mode-badge');
      badge.className = `mode-badge mode-${stats.mode}`;
      $('mode-badge-text').textContent =
        stats.mode === 'sim' ? '本地模拟池'
        : stats.mode === 'gemini' ? `Gemini · ${TokenEngine.config.geminiModel}`
        : `API · ${TokenEngine.config.openaiModel}`;

      // Freeze button
      const freezeBtn = $('btn-freeze-eating');
      freezeBtn.classList.toggle('is-frozen', stats.frozen);
      freezeBtn.setAttribute('aria-pressed', String(stats.frozen));
      $('freeze-icon').textContent = stats.frozen ? '🔒' : '🔓';
      $('freeze-label').textContent = stats.frozen ? '已锁停嘴' : '允许进食';

      // Meals Log
      const ul = $('meals-log-list');
      if (!stats.meals.length) {
        ul.innerHTML = '<li class="meals-empty">还没开始吃数学猫粮呢～</li>';
      } else {
        ul.innerHTML = stats.meals.map(m => `
          <li class="meal-item">
            <span class="meal-item-title" title="${escapeHtml(m.title)}">[${m.time}] ${escapeHtml(m.title)}</span>
            <span class="meal-item-tok mono">+${m.tokens.toLocaleString()} tok</span>
          </li>
        `).join('');
      }

      updateBurnRuleHint({ fullness: Math.round(pet.fullness), mood: Math.round(pet.mood) });
    }

    function escapeHtml(str) {
      return String(str).replace(/[&<>"']/g, (ch) => ({
        '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
      }[ch]));
    }

    TokenEngine.on('statsChange', renderTokenStats);

    TokenEngine.on('mealStarted', (info) => {
      const badge = $('scratch-tier-badge');
      badge.className = `tier-badge tier-${info.tier}`;
      badge.textContent = info.tierName;
      $('scratch-problem-title').textContent = info.title;
      $('scratch-live-tok').textContent = '+0 tok';
      $('scratch-stream').textContent = '✦ 小猫举起星光笔准备演算中...';
    });

    TokenEngine.on('mealProgress', (info) => {
      $('scratch-live-tok').textContent = `+${info.currentTokens.toLocaleString()} tok`;
      const box = $('scratch-stream');
      box.textContent = info.text;
      box.scrollTop = box.scrollHeight;
    });

    TokenEngine.on('mealFinished', (info) => {
      const badge = $('scratch-tier-badge');
      badge.className = 'tier-badge tier-0';
      badge.textContent = '已吃完✦';
      $('scratch-live-tok').textContent = `共 ${info.totalTokens.toLocaleString()} tok (入${info.promptTokens}/出${info.completionTokens})`;
    });

    TokenEngine.on('mealError', (info) => {
      const badge = $('scratch-tier-badge');
      badge.className = 'tier-badge tier-3';
      badge.textContent = '调用失败';
      $('scratch-stream').textContent = `⚠ ${info.message}`;
    });

    // Periodic refresh of rolling tok/min burn rate
    setInterval(() => renderTokenStats(TokenEngine.getStats()), 4000);

    // ==================== Toolbar & Buttons ====================
    $('btn-pet-quick').addEventListener('click', () => {
      Sound.ensureContext();
      pet.petStroke(20, true);
    });

    $('btn-feed-quick').addEventListener('click', () => {
      Sound.ensureContext();
      pet.triggerManualFeed();
    });

    $('btn-nuzzle-quick').addEventListener('click', () => {
      Sound.ensureContext();
      pet.triggerNuzzle();
    });

    $('btn-sound-toggle').addEventListener('click', (e) => {
      const next = !Sound.enabled;
      Sound.setEnabled(next);
      $('sound-icon').textContent = next ? '🔊' : '🔇';
      e.currentTarget.setAttribute('aria-pressed', String(next));
      if (next) Sound.playMeow('soft');
    });

    // Minimal Companion Mode Toggle
    function setMinimalMode(flag) {
      document.body.classList.toggle('minimal-mode', flag);
      $('minimal-bar').classList.toggle('hidden', !flag);
      $('btn-minimal-toggle').setAttribute('aria-pressed', String(flag));
    }

    $('btn-minimal-toggle').addEventListener('click', () => {
      setMinimalMode(!document.body.classList.contains('minimal-mode'));
    });
    $('btn-minimal-restore').addEventListener('click', () => setMinimalMode(false));
    $('btn-minimal-feed').addEventListener('click', () => {
      Sound.ensureContext();
      pet.triggerManualFeed();
    });

    // Freeze eating lock
    $('btn-freeze-eating').addEventListener('click', () => {
      TokenEngine.setFrozen(!TokenEngine.config.frozen);
    });

    // Pace buttons
    document.querySelectorAll('.pace-btn').forEach(btn => {
      btn.addEventListener('click', () => {
        document.querySelectorAll('.pace-btn').forEach(b => b.classList.remove('active'));
        btn.classList.add('active');
        pet.setPace(btn.dataset.pace);
      });
    });

    // Scratchpad collapse & clear log
    $('btn-scratch-collapse').addEventListener('click', (e) => {
      const body = $('scratchpad-body');
      const collapsed = body.classList.toggle('collapsed');
      e.currentTarget.textContent = collapsed ? '▴' : '▾';
    });
    $('btn-clear-log').addEventListener('click', () => TokenEngine.clearMealsLog());

    // ==================== Settings Modal Logic ====================
    const modal = $('settings-modal');
    let draftMode = TokenEngine.config.mode;

    function switchSettingsTab(mode) {
      draftMode = mode;
      document.querySelectorAll('.mode-tab').forEach(t => {
        t.classList.toggle('active', t.dataset.mode === mode);
      });
      $('pane-sim').classList.toggle('hidden', mode !== 'sim');
      $('pane-gemini').classList.toggle('hidden', mode !== 'gemini');
      $('pane-openai').classList.toggle('hidden', mode !== 'openai');
      $('test-conn-result').classList.add('hidden');
    }

    function openSettings() {
      const c = TokenEngine.config;
      $('input-sim-pool').value = c.simPoolTotal;
      $('input-gemini-key').value = c.geminiKey;
      $('input-gemini-model').value = c.geminiModel;
      $('input-gemini-base').value = c.geminiBase;
      $('input-openai-base').value = c.openaiBase;
      $('input-openai-model').value = c.openaiModel;
      $('input-openai-key').value = c.openaiKey;
      $('input-daily-cap').value = c.dailyCap;
      $('input-auto-eat').value = c.autoEat;
      switchSettingsTab(c.mode);
      modal.classList.remove('hidden');
    }

    function readDraftConfig() {
      return {
        mode: draftMode,
        simPoolTotal: Math.max(1000, Number($('input-sim-pool').value) || 100000),
        geminiKey: $('input-gemini-key').value.trim(),
        geminiModel: $('input-gemini-model').value.trim() || 'gemini-2.5-flash',
        geminiBase: $('input-gemini-base').value.trim() || 'https://generativelanguage.googleapis.com',
        openaiBase: $('input-openai-base').value.trim() || 'http://localhost:11434/v1',
        openaiModel: $('input-openai-model').value.trim() || 'qwen2.5:7b',
        openaiKey: $('input-openai-key').value.trim(),
        dailyCap: Math.max(500, Number($('input-daily-cap').value) || 30000),
        autoEat: $('input-auto-eat').value
      };
    }

    $('btn-settings-open').addEventListener('click', openSettings);
    $('btn-mode-badge').addEventListener('click', openSettings);
    $('btn-settings-close').addEventListener('click', () => modal.classList.add('hidden'));
    modal.addEventListener('click', (e) => {
      if (e.target === modal) modal.classList.add('hidden');
    });

    document.querySelectorAll('.mode-tab').forEach(tab => {
      tab.addEventListener('click', () => switchSettingsTab(tab.dataset.mode));
    });

    $('btn-refill-sim').addEventListener('click', () => {
      const next = TokenEngine.refillSimPool(50000);
      $('input-sim-pool').value = next;
      const res = $('test-conn-result');
      res.textContent = `已补货 +50,000 本地虚拟猫粮！当前池容量：${next.toLocaleString()} tokens`;
      res.className = 'test-result ok';
    });

    $('btn-test-conn').addEventListener('click', async () => {
      const resEl = $('test-conn-result');
      resEl.textContent = '正在测试连接与猫粮通道...';
      resEl.className = 'test-result ok';
      const out = await TokenEngine.testConnection(readDraftConfig());
      resEl.textContent = out.message;
      resEl.className = `test-result ${out.ok ? 'ok' : 'err'}`;
    });

    $('btn-save-settings').addEventListener('click', () => {
      TokenEngine.saveConfig(readDraftConfig());
      renderTokenStats(TokenEngine.getStats());
      modal.classList.add('hidden');
      pet.say('猫粮引擎配置已更新！随时准备陪主人玩喵✦', 3200);
    });

    $('btn-reset-today').addEventListener('click', () => {
      TokenEngine.resetToday();
      const resEl = $('test-conn-result');
      resEl.textContent = '已清空今日 Token 消耗计数与数学猫粮账单。';
      resEl.className = 'test-result ok';
    });

    // Initial Render & Launch
    renderTokenStats(TokenEngine.getStats());
    pet.notifyPosition();
    pet.start();
  }

  document.addEventListener('DOMContentLoaded', bootstrap);
})(window);
