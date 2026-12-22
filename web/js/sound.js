/* Cute Web Audio API Synthesizer for Gemini Cat Pet (zero external audio files) */
(function (global) {
  'use strict';

  class PetSound {
    constructor() {
      this.ctx = null;
      this.enabled = true;
      this.lastPurrAt = 0;
      this.lastTickAt = 0;
    }

    ensureContext() {
      if (!this.enabled) return null;
      if (!this.ctx) {
        const AudioCtx = global.AudioContext || global.webkitAudioContext;
        if (!AudioCtx) return null;
        this.ctx = new AudioCtx();
      }
      if (this.ctx.state === 'suspended') {
        this.ctx.resume().catch(() => {});
      }
      return this.ctx;
    }

    setEnabled(flag) {
      this.enabled = !!flag;
    }

    /** Soft cute melodic "Mew~" (for tired reminder / nuzzle greeting) */
    playMeow(style = 'soft') {
      const ctx = this.ensureContext();
      if (!ctx) return;

      const now = ctx.currentTime;
      const osc = ctx.createOscillator();
      const osc2 = ctx.createOscillator();
      const filter = ctx.createBiquadFilter();
      const gain = ctx.createGain();

      osc.type = 'triangle';
      osc2.type = 'sine';

      const base = style === 'sleepy' ? 520 : style === 'excited' ? 700 : 610;
      const peak = style === 'sleepy' ? 680 : style === 'excited' ? 980 : 860;
      const end = style === 'sleepy' ? 430 : 540;
      const dur = style === 'sleepy' ? 0.56 : 0.42;

      osc.frequency.setValueAtTime(base, now);
      osc.frequency.exponentialRampToValueAtTime(peak, now + dur * 0.32);
      osc.frequency.exponentialRampToValueAtTime(end, now + dur);

      osc2.frequency.setValueAtTime(base * 2.01, now);
      osc2.frequency.exponentialRampToValueAtTime(peak * 1.98, now + dur * 0.32);
      osc2.frequency.exponentialRampToValueAtTime(end * 1.95, now + dur);

      filter.type = 'bandpass';
      filter.frequency.setValueAtTime(1100, now);
      filter.frequency.exponentialRampToValueAtTime(1850, now + dur * 0.35);
      filter.frequency.exponentialRampToValueAtTime(950, now + dur);
      filter.Q.value = 2.4;

      gain.gain.setValueAtTime(0.001, now);
      gain.gain.linearRampToValueAtTime(0.14, now + 0.05);
      gain.gain.exponentialRampToValueAtTime(0.001, now + dur);

      const g2 = ctx.createGain();
      g2.gain.value = 0.28;

      osc.connect(filter);
      osc2.connect(g2);
      g2.connect(filter);
      filter.connect(gain);
      gain.connect(ctx.destination);

      osc.start(now);
      osc2.start(now);
      osc.stop(now + dur + 0.04);
      osc2.stop(now + dur + 0.04);
    }

    /** Cozy warm purr pulse while being petted */
    playPurr() {
      const nowMs = Date.now();
      if (nowMs - this.lastPurrAt < 260) return;
      this.lastPurrAt = nowMs;

      const ctx = this.ensureContext();
      if (!ctx) return;

      const now = ctx.currentTime;
      const carrier = ctx.createOscillator();
      const lfo = ctx.createOscillator();
      const lfoGain = ctx.createGain();
      const gain = ctx.createGain();
      const filter = ctx.createBiquadFilter();

      carrier.type = 'sawtooth';
      carrier.frequency.setValueAtTime(108, now);
      carrier.frequency.linearRampToValueAtTime(92, now + 0.24);

      lfo.type = 'sine';
      lfo.frequency.value = 26;
      lfoGain.gain.value = 0.04;

      filter.type = 'lowpass';
      filter.frequency.value = 240;

      gain.gain.setValueAtTime(0.001, now);
      gain.gain.linearRampToValueAtTime(0.075, now + 0.06);
      gain.gain.exponentialRampToValueAtTime(0.001, now + 0.26);

      lfo.connect(lfoGain);
      lfoGain.connect(gain.gain);
      carrier.connect(filter);
      filter.connect(gain);
      gain.connect(ctx.destination);

      carrier.start(now);
      lfo.start(now);
      carrier.stop(now + 0.28);
      lfo.stop(now + 0.28);
    }

    /** Sparkly ascending star chime when finishing a Token math meal or happy jump */
    playSparkle(notes = [587.33, 739.99, 880, 1174.66]) {
      const ctx = this.ensureContext();
      if (!ctx) return;

      const now = ctx.currentTime;
      notes.forEach((freq, idx) => {
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        const t = now + idx * 0.055;

        osc.type = 'sine';
        osc.frequency.setValueAtTime(freq, t);

        gain.gain.setValueAtTime(0.001, t);
        gain.gain.linearRampToValueAtTime(0.075, t + 0.015);
        gain.gain.exponentialRampToValueAtTime(0.001, t + 0.28);

        osc.connect(gain);
        gain.connect(ctx.destination);

        osc.start(t);
        osc.stop(t + 0.3);
      });
    }

    /** Subtle rhythmic crunch/chalk tick while furiously computing math tokens */
    playMathTick(tier = 1) {
      const nowMs = Date.now();
      const minGap = tier >= 3 ? 75 : 130;
      if (nowMs - this.lastTickAt < minGap) return;
      this.lastTickAt = nowMs;

      const ctx = this.ensureContext();
      if (!ctx) return;

      const now = ctx.currentTime;
      const osc = ctx.createOscillator();
      const gain = ctx.createGain();

      const scale = tier >= 3
        ? [523.25, 659.25, 783.99, 987.77, 1046.5, 1318.5]
        : [440, 523.25, 659.25, 783.99];
      const freq = scale[Math.floor(Math.random() * scale.length)];

      osc.type = 'triangle';
      osc.frequency.setValueAtTime(freq, now);

      gain.gain.setValueAtTime(0.001, now);
      gain.gain.linearRampToValueAtTime(0.032, now + 0.008);
      gain.gain.exponentialRampToValueAtTime(0.001, now + 0.065);

      osc.connect(gain);
      gain.connect(ctx.destination);

      osc.start(now);
      osc.stop(now + 0.07);
    }
  }

  global.GeminiPet = global.GeminiPet || {};
  global.GeminiPet.Sound = new PetSound();
})(window);
