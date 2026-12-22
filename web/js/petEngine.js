/* Autonomous Gemini Cat Pet Behavior, Physics, Petting & State Machine */
(function (global) {
  'use strict';

  const STICKERS = {
    idle:          { file: 'assets/stickers/idle.png',          label: '乖巧待机', dot: '#a78bfa' },
    happy:         { file: 'assets/stickers/happy.png',         label: '开心撒欢', dot: '#ffc857' },
    petted:        { file: 'assets/stickers/petted.png',        label: '被撸享受', dot: '#ff4d8d' },
    nuzzle:        { file: 'assets/stickers/nuzzle.png',        label: '蹭蹭撒娇', dot: '#f472b6' },
    tired_meow:    { file: 'assets/stickers/tired_meow.png',    label: '玩累求撸', dot: '#7dd3fc' },
    hungry:        { file: 'assets/stickers/hungry.png',        label: '饿了找粮', dot: '#fb923c' },
    starving_math: { file: 'assets/stickers/starving_math.png', label: '狂暴算高数', dot: '#ff4d8d' },
    full_sleepy:   { file: 'assets/stickers/full_sleepy.png',   label: '吃饱打盹', dot: '#5eead4' }
  };

  const LINES = {
    welcome: [
      '喵呜~ 我是你的星夜猫娘米妮！滑动鼠标就能撸我，饿了会自己啃数学题吃 Token 哦✦',
      '主人来啦！我现在饱饱的很乖，不会乱烧你的 Token，先摸摸头嘛~'
    ],
    petted: [
      '呼噜呼噜~ 好舒服呀主人，再多摸两下嘛♡',
      '喵呜 >w< 飞机耳都藏不住啦，主人手心暖暖的~',
      '贴贴！被撸得好开心，决定继续省着点吃 Token 哦♪',
      '呼噜噜~ 精力瞬间充满啦，最喜欢主人了♡'
    ],
    nuzzle: [
      '蹭蹭屏幕~ 主人别光看别处嘛，看看小猫好不好♡',
      '蹭蹭你的鼠标~ 没事的时候人家就想黏在你旁边撒娇！',
      '贴脸蹭蹭！今天也要元气满满哦，摸我一下我就给你打气✦',
      '咕噜咕噜蹭过来~ 主人忙累了就撸两把小猫吧~'
    ],
    tired_meow: [
      '喵~ 玩累啦…耳朵都垂下来了，主人快来撸撸我充充电嘛！',
      '喵呜~ 跑来跑去没力气了，要主人摸头才能回血哦…',
      '咪~ 提醒一下！有一只玩累的小猫正在等待被撸！'
    ],
    hungry: [
      '咕噜噜…肚子有点空了，我偷偷算道简单算术题垫垫肚子哦✦',
      '碗空啦…稍微啃几十个 Token 小饼干不过分吧喵？',
      '有点饿了，做道小方程填填肚子，马上就好~'
    ],
    starving_math: [
      '饿疯啦！！戴上金丝学者眼镜——泰勒展开 + 矩阵特征值狂炫 Token！！',
      '喵呜呜太饿了！！打开全息数学板，必须手推傅里叶变换和黎曼级数才吃得饱！！',
      '双龙星猫学霸模式开启！疯狂演算中，Token 猫粮全部到碗里来！！✦'
    ],
    full_sleepy: [
      '吃得圆滚滚的~ 抱紧星星抱枕打个盹，现在绝对零 Token 消耗哦 zZz',
      '饱饱的好幸福~ 乖乖停嘴睡觉，绝不浪费主人一粒 Token~'
    ],
    happy: [
      '金色折纸千纸鹤起飞！现在又饱又开心，全力给主人加油✦',
      '耶！心情超棒，完全不想做数学题，只想陪主人玩~'
    ],
    drag: [
      '哇呀！被拎起来啦~ 要把我放到哪里去呀喵？',
      '悬空漂浮中~ 轻点放人家下来嘛！'
    ],
    capBlocked: [
      '呜…今天达到安全消耗上限啦，我先忍住不吃，主人记得摸摸我安慰一下！'
    ],
    frozenBlocked: [
      '停嘴锁锁住啦…小猫乖乖不动你的 Token，但好想被主人摸摸头~'
    ]
  };

  const PACE_MULTIPLIERS = {
    chill: 0.45,
    normal: 1.0,
    turbo: 3.4
  };

  function pick(arr) {
    return arr[Math.floor(Math.random() * arr.length)];
  }

  function clamp(v, lo, hi) {
    return Math.max(lo, Math.min(hi, v));
  }

  class PetEngine {
    constructor(tokenEngine, sound, callbacks) {
      this.tokenEngine = tokenEngine;
      this.sound = sound;
      this.cb = callbacks || {};

      // Core Vitals (0 - 100)
      this.fullness = 78;
      this.mood = 84;
      this.energy = 86;
      this.petCount = 0;
      this.pace = 'normal';

      // Spatial Physics
      this.size = 236;
      this.x = Math.max(120, (window.innerWidth - this.size) / 2);
      this.y = Math.max(120, (window.innerHeight - this.size) / 2 - 20);
      this.vx = 0;
      this.vy = 0;
      this.targetX = this.x;
      this.targetY = this.y;
      this.mouseX = window.innerWidth / 2;
      this.mouseY = window.innerHeight / 2;

      // State Machine
      this.state = 'idle';
      this.isDragging = false;
      this.pettingUntil = 0;
      this.nuzzleUntil = 0;
      this.happyUntil = 0;
      this.sleepUntil = 0;
      this.nextWanderAt = Date.now() + 2600;
      this.nextNuzzleAt = Date.now() + 14000;
      this.nextTiredMeowAt = 0;
      this.nextAutoEatAt = Date.now() + 3500;
      this.strokeAccum = 0;
      this.lastTick = performance.now();

      this.preloadStickers();
      this.wireTokenEvents();
    }

    preloadStickers() {
      Object.values(STICKERS).forEach(s => {
        const img = new Image();
        img.src = s.file;
      });
    }

    wireTokenEvents() {
      this.tokenEngine.on('mealStarted', (info) => {
        if (info.tier >= 2) {
          this.setState('starving_math');
          this.say(pick(LINES.starving_math), 4800, true);
        } else {
          this.setState('hungry');
          this.say(pick(LINES.hungry), 3600, true);
        }
      });

      this.tokenEngine.on('mealProgress', (info) => {
        this.sound.playMathTick(info.tier);
        if (Math.random() < (info.tier >= 3 ? 0.42 : 0.2)) {
          const glyphs = info.tier >= 3
            ? ['∫', '∑', 'π', '∞', '∇', '√', 'λ', '∂', 'ζ(2)']
            : ['+', '×', '=', '÷', 'x'];
          this.emitParticle('math', pick(glyphs));
        }
      });

      this.tokenEngine.on('mealFinished', (info) => {
        this.fullness = clamp(this.fullness + (info.fullnessGain || 24), 0, 100);
        this.mood = clamp(this.mood + 10, 0, 100);
        this.sound.playSparkle();
        this.emitParticle('token', `+${info.totalTokens.toLocaleString()} tok ✦`);
        for (let i = 0; i < 4; i++) this.emitParticle('star', '✦');

        if (this.fullness >= 78) {
          this.sleepUntil = Date.now() + 9000;
          this.setState('full_sleepy');
          this.say(`嗝~ 吃掉 ${info.totalTokens.toLocaleString()} Token，肚子圆滚滚啦，乖乖停嘴打盹 zZz`, 5200);
        } else {
          this.happyUntil = Date.now() + 4200;
          this.setState('happy');
          this.say(`嚼嚼嚼！吃了 ${info.totalTokens.toLocaleString()} Token 猫粮，好香喵✦`, 4200);
        }
        this.nextAutoEatAt = Date.now() + (this.pace === 'turbo' ? 3500 : 7500);
        this.notifyVitals();
      });

      this.tokenEngine.on('mealAborted', (info) => {
        this.setState('idle');
        this.say(info.reason || '已放下笔乖乖待机~', 3200);
      });

      this.tokenEngine.on('mealError', (info) => {
        this.setState('hungry');
        this.say(info.message, 6000);
      });

      this.tokenEngine.on('eatBlocked', (info) => {
        if (info.reason === 'cap') {
          this.say(pick(LINES.capBlocked), 4500);
        } else if (info.reason === 'frozen') {
          this.say(pick(LINES.frozenBlocked), 4000);
        } else if (info.reason === 'empty_sim') {
          this.say(info.message, 5000);
        }
      });
    }

    start() {
      this.notifyState();
      this.notifyVitals();
      setTimeout(() => {
        this.say(pick(LINES.welcome), 6200);
      }, 650);

      const loop = (now) => {
        const dt = Math.min(0.08, (now - this.lastTick) / 1000);
        this.lastTick = now;
        this.update(dt);
        requestAnimationFrame(loop);
      };
      requestAnimationFrame(loop);
    }

    setPace(pace) {
      if (!PACE_MULTIPLIERS[pace]) return;
      this.pace = pace;
      const tip = pace === 'turbo'
        ? '已切换演示加速！小猫会更快饿并展示狂算高数吃 Token 哦✦'
        : pace === 'chill'
        ? '已切换休闲陪伴模式，慢悠悠地陪着主人~'
        : '已切换标准陪伴节奏~';
      this.say(tip, 3600);
    }

    setMouse(x, y) {
      this.mouseX = x;
      this.mouseY = y;
    }

    getBounds() {
      const marginX = 32;
      const marginTop = 128;
      const marginBottom = 112;
      const w = window.innerWidth;
      const h = window.innerHeight;
      return {
        minX: marginX,
        maxX: Math.max(marginX, w - this.size - marginX),
        minY: marginTop,
        maxY: Math.max(marginTop, h - this.size - marginBottom)
      };
    }

    /** Called when user drags or releases pet */
    startDrag() {
      this.isDragging = true;
      this.nuzzleUntil = 0;
      this.say(pick(LINES.drag), 2400);
    }

    dragTo(x, y) {
      const b = this.getBounds();
      this.x = clamp(x, 0, Math.max(0, window.innerWidth - this.size));
      this.y = clamp(y, 0, Math.max(0, window.innerHeight - this.size));
      this.targetX = clamp(this.x, b.minX, b.maxX);
      this.targetY = clamp(this.y, b.minY, b.maxY);
      this.notifyPosition();
    }

    endDrag() {
      this.isDragging = false;
      this.nextWanderAt = Date.now() + 2800;
    }

    /** Called on gentle stroking movement over the pet OR quick tap/button */
    petStroke(strength = 1, burst = false) {
      const now = Date.now();
      this.strokeAccum += strength;
      if (!burst && this.strokeAccum < 14) return;
      this.strokeAccum = 0;

      const wasTired = this.energy < 38 || this.state === 'tired_meow';

      this.petCount += 1;
      this.mood = clamp(this.mood + (burst ? 9 : 4.5), 0, 100);
      this.energy = clamp(this.energy + (burst ? 16 : 7.5), 0, 100);
      this.pettingUntil = now + (burst ? 2600 : 1800);
      this.sleepUntil = 0;

      // Only switch visual to petted if not mid-starving-math (or let petting soothe her!)
      if (!this.tokenEngine.isEating) {
        this.setState('petted');
      }

      this.sound.playPurr();
      if (burst || Math.random() < 0.35) {
        this.sound.playMeow('excited');
      }

      const heartCount = burst ? 5 : 2;
      for (let i = 0; i < heartCount; i++) {
        this.emitParticle('heart', Math.random() < 0.7 ? '♥' : '♡');
      }
      if (this.cb.onPetPop) this.cb.onPetPop();

      if (wasTired && this.energy >= 52) {
        this.say('呼噜噜~ 被主人撸完元气恢复啦！又能开开心心陪你玩了♡', 4000);
      } else if (burst || Math.random() < 0.25) {
        this.say(pick(LINES.petted), 3400);
      }

      this.notifyVitals();
    }

    /** Manually call the cat to glide over and nuzzle */
    triggerNuzzle() {
      if (this.tokenEngine.isEating) {
        this.say('正在啃数学题呢，吃完这口马上过来蹭你喵！', 2800);
        return;
      }
      const b = this.getBounds();
      // Approach mouse cursor softly (offset slightly so it rubs right beside cursor)
      const offsetX = this.mouseX > window.innerWidth * 0.5 ? -this.size * 0.78 : this.size * 0.2;
      this.targetX = clamp(this.mouseX + offsetX, b.minX, b.maxX);
      this.targetY = clamp(this.mouseY - this.size * 0.45, b.minY, b.maxY);
      this.nuzzleUntil = Date.now() + 5600;
      this.mood = clamp(this.mood + 6, 0, 100);
      this.setState('nuzzle');
      this.sound.playMeow('soft');
      this.say(pick(LINES.nuzzle), 4400);
      for (let i = 0; i < 3; i++) this.emitParticle('heart', '♥');
      this.notifyVitals();
    }

    /** Manually feed one Token math meal right now */
    triggerManualFeed(forcedTier = null) {
      if (this.tokenEngine.isEating) {
        this.say('嘴里还在嚼这道数学题呢，稍等一下喵！', 2600);
        return;
      }
      let tier = forcedTier;
      if (!tier) {
        if (this.fullness < 36) tier = 3;
        else if (this.fullness < 68) tier = 2;
        else tier = 1;
      }
      if (this.fullness >= 88 && !forcedTier) {
        this.say('其实已经饱饱的啦~ 不过主人亲手喂的小零食我还是勉为其难吃一口！(轻量算术)', 3800);
      }
      this.tokenEngine.eatMathMeal(tier);
    }

    /** Interactive sticker dock preview / trigger */
    triggerStickerDemo(stateKey) {
      const now = Date.now();
      if (stateKey === 'petted') {
        this.petStroke(20, true);
        return;
      }
      if (stateKey === 'nuzzle') {
        this.triggerNuzzle();
        return;
      }
      if (stateKey === 'happy') {
        if (!this.tokenEngine.isEating) {
          this.fullness = Math.max(this.fullness, 78);
          this.mood = Math.max(this.mood, 90);
          this.happyUntil = now + 5200;
          this.setState('happy');
          this.sound.playSparkle();
          this.say(pick(LINES.happy), 4000);
          for (let i = 0; i < 4; i++) this.emitParticle('star', '✦');
          this.notifyVitals();
        }
        return;
      }
      if (stateKey === 'tired_meow') {
        if (!this.tokenEngine.isEating) {
          this.energy = 24;
          this.pettingUntil = 0;
          this.nuzzleUntil = 0;
          this.happyUntil = 0;
          this.setState('tired_meow');
          this.sound.playMeow('sleepy');
          this.say(pick(LINES.tired_meow), 4800);
          this.nextTiredMeowAt = now + 10000;
          this.notifyVitals();
        }
        return;
      }
      if (stateKey === 'hungry') {
        this.fullness = 52;
        this.sleepUntil = 0;
        this.notifyVitals();
        this.triggerManualFeed(1);
        return;
      }
      if (stateKey === 'starving_math') {
        this.fullness = 22;
        this.sleepUntil = 0;
        this.notifyVitals();
        this.triggerManualFeed(3);
        return;
      }
      if (stateKey === 'full_sleepy') {
        this.tokenEngine.abortCurrentMeal('切换成吃饱打盹状态啦~');
        this.fullness = 95;
        this.mood = 90;
        this.sleepUntil = now + 10000;
        this.setState('full_sleepy');
        this.say(pick(LINES.full_sleepy), 4500);
        this.notifyVitals();
        return;
      }
      // idle
      this.pettingUntil = 0;
      this.nuzzleUntil = 0;
      this.happyUntil = 0;
      this.sleepUntil = 0;
      if (!this.tokenEngine.isEating) {
        this.fullness = Math.max(this.fullness, 76);
        this.energy = Math.max(this.energy, 70);
        this.setState('idle');
        this.say('乖乖待机中~ 主人随时可以摸我哦✦', 3000);
        this.notifyVitals();
      }
    }

    update(dt) {
      const now = Date.now();
      const mult = PACE_MULTIPLIERS[this.pace] || 1;

      // 1. Decay vitals gently over time
      if (!this.tokenEngine.isEating) {
        // Fullness drops slowly (in normal pace: ~0.55/sec -> gets hungry after ~30-45s)
        this.fullness = clamp(this.fullness - 0.55 * mult * dt, 0, 100);
      }

      // Playing / active states consume play energy; resting/sleeping recovers slightly
      if (this.state === 'happy' || this.state === 'nuzzle' || this.state === 'idle') {
        this.energy = clamp(this.energy - 0.62 * mult * dt, 0, 100);
      } else if (this.state === 'full_sleepy') {
        this.energy = clamp(this.energy + 1.2 * dt, 0, 100);
      }

      // Mood drifts slightly if hungry or tired
      if (this.fullness < 30 || this.energy < 28) {
        this.mood = clamp(this.mood - 0.5 * mult * dt, 10, 100);
      } else if (this.fullness >= 70) {
        this.mood = clamp(this.mood + 0.15 * dt, 0, 100);
      }

      // 2. Hunger-driven Auto Token Eating!
      // Rule: If NOT hungry (fullness >= 72) and happy -> NEVER compute math! Zero token burn.
      const autoEatAllowed = this.tokenEngine.config.autoEat === 'on' && !this.tokenEngine.config.frozen;
      if (autoEatAllowed && !this.tokenEngine.isEating && now >= this.nextAutoEatAt && now > this.pettingUntil) {
        if (this.fullness < 34) {
          // SUPER HUNGRY -> Tier 3 Complex High-Math Frenzy!
          this.nextAutoEatAt = now + (this.pace === 'turbo' ? 3200 : 7500);
          this.tokenEngine.eatMathMeal(3);
        } else if (this.fullness < 50) {
          // HUNGRY -> Tier 2 Medium Math Meal
          this.nextAutoEatAt = now + (this.pace === 'turbo' ? 4200 : 9500);
          this.tokenEngine.eatMathMeal(2);
        } else if (this.fullness < 68) {
          // LIGHTLY HUNGRY -> Tier 1 Quick Arithmetic Snack
          this.nextAutoEatAt = now + (this.pace === 'turbo' ? 5000 : 12000);
          this.tokenEngine.eatMathMeal(1);
        }
      }

      // 3. Autonomous Nuzzling ("平时没事会蹭蹭你/屏幕撒娇")
      if (!this.isDragging && !this.tokenEngine.isEating && now >= this.nextNuzzleAt && this.fullness >= 58 && this.energy >= 38 && now > this.pettingUntil) {
        this.nextNuzzleAt = now + (this.pace === 'turbo' ? 11000 : 21000) + Math.random() * 7000;
        this.triggerNuzzle();
      }

      // 4. Tired Meowing Reminder ("玩累了会喵喵叫提醒你去撸它")
      if (!this.tokenEngine.isEating && this.energy < 34 && now > this.pettingUntil && now >= this.nextTiredMeowAt) {
        this.nextTiredMeowAt = now + (this.pace === 'turbo' ? 7500 : 14000);
        this.sound.playMeow('sleepy');
        this.say(pick(LINES.tired_meow), 4800);
        this.emitParticle('star', '♪');
      }

      // 5. Evaluate Priority State Machine
      let nextState = this.state;
      if (this.tokenEngine.isEating) {
        nextState = this.fullness < 45 ? 'starving_math' : 'hungry';
      } else if (now < this.pettingUntil) {
        nextState = 'petted';
      } else if (this.fullness < 36) {
        nextState = 'starving_math';
      } else if (this.fullness < 68) {
        nextState = 'hungry';
      } else if (this.energy < 34) {
        nextState = 'tired_meow';
      } else if (now < this.nuzzleUntil) {
        nextState = 'nuzzle';
      } else if (now < this.sleepUntil) {
        nextState = 'full_sleepy';
      } else if (now < this.happyUntil || (this.fullness >= 82 && this.mood >= 88)) {
        nextState = 'happy';
      } else {
        nextState = 'idle';
      }
      if (nextState !== this.state) {
        this.setState(nextState);
      }

      // 6. Smooth Spatial Movement across Viewport
      if (!this.isDragging) {
        if (now >= this.nextWanderAt && this.state !== 'nuzzle' && this.state !== 'petted' && this.state !== 'full_sleepy' && this.state !== 'tired_meow') {
          this.pickWanderTarget();
          this.nextWanderAt = now + 4500 + Math.random() * 5200;
        }

        // During nuzzle, gently hug near mouse or screen edge
        const speed = this.state === 'nuzzle' ? 3.4 : this.state === 'starving_math' ? 2.2 : 1.45;
        const dx = this.targetX - this.x;
        const dy = this.targetY - this.y;
        const dist = Math.hypot(dx, dy);

        if (dist > 2) {
          this.x += dx * Math.min(1, speed * dt);
          this.y += dy * Math.min(1, speed * dt);
          this.notifyPosition();
        }
      }

      // Periodic UI meter update (~5fps throttle)
      this._uiAccum = (this._uiAccum || 0) + dt;
      if (this._uiAccum >= 0.22) {
        this._uiAccum = 0;
        this.notifyVitals();
      }
    }

    pickWanderTarget() {
      const b = this.getBounds();
      // Keep wandering nicely in the open center band so she rarely sits behind corner HUD cards
      const safeMinX = Math.min(b.maxX, Math.max(b.minX, window.innerWidth * 0.24));
      const safeMaxX = Math.max(safeMinX, window.innerWidth * 0.72 - this.size * 0.5);
      const safeMinY = Math.min(b.maxY, Math.max(b.minY, window.innerHeight * 0.14));
      const safeMaxY = Math.max(safeMinY, window.innerHeight * 0.62 - this.size * 0.3);

      this.targetX = safeMinX + Math.random() * Math.max(20, safeMaxX - safeMinX);
      this.targetY = safeMinY + Math.random() * Math.max(20, safeMaxY - safeMinY);
    }

    setState(newState) {
      if (!STICKERS[newState]) return;
      this.state = newState;
      this.notifyState();
    }

    say(text, durationMs = 3600, isMath = false) {
      if (this.cb.onBubble) this.cb.onBubble(text, durationMs, isMath);
    }

    emitParticle(kind, text) {
      if (this.cb.onParticle) {
        this.cb.onParticle(kind, text, this.x + this.size * 0.5, this.y + this.size * 0.35);
      }
    }

    notifyPosition() {
      if (this.cb.onPosition) this.cb.onPosition(this.x, this.y);
    }

    notifyState() {
      if (this.cb.onState) this.cb.onState(this.state, STICKERS[this.state]);
    }

    notifyVitals() {
      if (this.cb.onVitals) {
        this.cb.onVitals({
          fullness: Math.round(this.fullness),
          mood: Math.round(this.mood),
          energy: Math.round(this.energy),
          petCount: this.petCount,
          state: this.state
        });
      }
    }
  }

  global.GeminiPet = global.GeminiPet || {};
  global.GeminiPet.STICKERS = STICKERS;
  global.GeminiPet.PetEngine = PetEngine;
})(window);
