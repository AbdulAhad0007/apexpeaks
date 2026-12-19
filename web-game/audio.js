// Procedural Web Audio engine for Apex Peaks
// Synthesizes RPM-based engine sound, nitro boost, coins, fuel, checkpoints, crashes, and UI clicks.

export class SoundEngine {
  constructor() {
    this.ctx = null;
    this.muted = false;
    this.engineOsc = null;
    this.engineSub = null;
    this.engineGain = null;
    this.started = false;
  }

  unlock() {
    if (this.started) {
      if (this.ctx && this.ctx.state === 'suspended') {
        this.ctx.resume().catch(() => {});
      }
      return;
    }
    try {
      const AudioCtx = window.AudioContext || window.webkitAudioContext;
      this.ctx = new AudioCtx();
      this.engineGain = this.ctx.createGain();
      this.engineGain.gain.value = 0.0;

      const filter = this.ctx.createBiquadFilter();
      filter.type = 'lowpass';
      filter.frequency.value = 420;

      this.engineOsc = this.ctx.createOscillator();
      this.engineOsc.type = 'sawtooth';
      this.engineOsc.frequency.value = 55;

      this.engineSub = this.ctx.createOscillator();
      this.engineSub.type = 'triangle';
      this.engineSub.frequency.value = 28;

      this.engineOsc.connect(filter);
      this.engineSub.connect(filter);
      filter.connect(this.engineGain);
      this.engineGain.connect(this.ctx.destination);

      this.engineOsc.start();
      this.engineSub.start();
      this.started = true;
    } catch {
      // Web Audio unavailable
    }
  }

  setMuted(m) {
    this.muted = m;
    if (this.engineGain && this.ctx) {
      this.engineGain.gain.setTargetAtTime(m ? 0 : 0.04, this.ctx.currentTime, 0.05);
    }
  }

  updateEngine(rpmRatio, active, nitroOn) {
    if (!this.started || !this.ctx || !this.engineGain) return;
    if (this.muted || !active) {
      this.engineGain.gain.setTargetAtTime(0, this.ctx.currentTime, 0.08);
      return;
    }
    const baseFreq = 48 + rpmRatio * 140 + (nitroOn ? 45 : 0);
    this.engineOsc.frequency.setTargetAtTime(baseFreq, this.ctx.currentTime, 0.05);
    this.engineSub.frequency.setTargetAtTime(baseFreq * 0.5, this.ctx.currentTime, 0.05);
    this.engineGain.gain.setTargetAtTime(nitroOn ? 0.095 : 0.05 + rpmRatio * 0.03, this.ctx.currentTime, 0.05);
  }

  playTone(freq, duration, type = 'sine', volume = 0.12, slideTo = null) {
    if (this.muted || !this.ctx) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(freq, now);
    if (slideTo !== null) {
      osc.frequency.exponentialRampToValueAtTime(Math.max(20, slideTo), now + duration);
    }
    gain.gain.setValueAtTime(volume, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + duration);
    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + duration);
  }

  playCoin() {
    this.playTone(980, 0.09, 'sine', 0.11, 1320);
    setTimeout(() => this.playTone(1320, 0.12, 'triangle', 0.08, 1680), 45);
  }

  playFuel() {
    this.playTone(440, 0.12, 'triangle', 0.12, 660);
    setTimeout(() => this.playTone(660, 0.16, 'sine', 0.10, 880), 75);
  }

  playCheckpoint() {
    this.playTone(523, 0.12, 'triangle', 0.12);
    setTimeout(() => this.playTone(659, 0.12, 'triangle', 0.12), 90);
    setTimeout(() => this.playTone(784, 0.22, 'triangle', 0.14), 180);
  }

  playCrash() {
    this.playTone(140, 0.28, 'sawtooth', 0.18, 32);
  }

  playClick() {
    this.playTone(620, 0.05, 'sine', 0.07, 480);
  }
}
