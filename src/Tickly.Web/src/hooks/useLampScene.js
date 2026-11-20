import { useEffect } from 'react';
import { gsap } from 'gsap';
import { Draggable } from 'gsap/Draggable';

gsap.registerPlugin(Draggable);

// Lamp scene engine (cord, GSAP, sound, particles). The form itself lives in AuthCard.
// lampApi.current exposes { isOn(), pull() } so the form can ask the lamp to switch on.
export default function useLampScene(lampApi) {
  useEffect(() => {
    const body = document.body;
    const $ = (selector) => document.querySelector(selector);
    const $$ = (selector) => [...document.querySelectorAll(selector)];

    const cordBead = $('#cordBead');
    const cordHit = $('#cordHit');
    const elasticCord = $('#elasticCord');
    const shadeAssembly = $('#shadeAssembly');
    const soundToggle = $('#soundToggle');
    const loginCard = $('#loginCard');
    const canvas = $('#dustCanvas');
    const formStage = $('.form-stage');

    if (!cordBead || !canvas || !loginCard) return undefined;

    let isOn = false;
    let isSoundEnabled = true;
    let isSimulatingPull = false;
    let currentColor = 'amber';
    let audioCtx = null;
    let twangAmp = 0;
    let twangStartTime = 0;
    let animationFrame = 0;
    const timers = new Set();
    const addTimer = (callback, delay) => {
      const id = window.setTimeout(() => {
        timers.delete(id);
        callback();
      }, delay);
      timers.add(id);
      return id;
    };

    const ANCHOR_X = 245;
    const ANCHOR_Y = 212;
    const REST_X = 245;
    const REST_Y = 300;
    const MAX_STRETCH = 120;
    const TRIGGER_PULL = 32;

    const particleThemes = {
      amber: { fill: '255, 205, 120', glow: '255, 185, 80' },
      cyan: { fill: '140, 245, 255', glow: '0, 240, 255' },
      rose: { fill: '255, 160, 200', glow: '255, 51, 133' },
      mint: { fill: '160, 255, 200', glow: '0, 230, 118' },
      moonlight: { fill: '220, 235, 255', glow: '200, 220, 255' },
    };
    let activeParticleTheme = particleThemes.amber;

    function renderElasticString(curX, curY) {
      let twangOffset = 0;
      if (twangAmp > 0.05) {
        const elapsed = performance.now() - twangStartTime;
        twangOffset = Math.sin(elapsed * 0.05) * twangAmp;
      }
      const midX = (ANCHOR_X + curX) / 2 + twangOffset;
      const midY = (ANCHOR_Y + curY) / 2;
      const stretchRatio = Math.max(1, (curY - ANCHOR_Y) / (REST_Y - ANCHOR_Y));
      const strokeWidth = Math.max(1.6, 2.6 / Math.sqrt(stretchRatio));
      elasticCord.setAttribute('d', `M ${ANCHOR_X} ${ANCHOR_Y} Q ${midX} ${midY} ${curX} ${curY}`);
      elasticCord.setAttribute('stroke-width', strokeWidth.toFixed(2));
    }

    function initAudio() {
      if (!audioCtx) {
        const AudioContextClass = window.AudioContext || window.webkitAudioContext;
        if (AudioContextClass) audioCtx = new AudioContextClass();
      }
      if (audioCtx?.state === 'suspended') audioCtx.resume();
    }

    function playElasticPluckSound(pullDist, turningOn) {
      if (!isSoundEnabled) return;
      try {
        initAudio();
        if (!audioCtx) return;
        const now = audioCtx.currentTime;
        const osc = audioCtx.createOscillator();
        const oscGain = audioCtx.createGain();
        osc.type = 'triangle';
        osc.frequency.setValueAtTime(480 + Math.min(260, pullDist * 3), now);
        osc.frequency.exponentialRampToValueAtTime(140, now + 0.12);
        oscGain.gain.setValueAtTime(0.4, now);
        oscGain.gain.exponentialRampToValueAtTime(0.001, now + 0.14);
        osc.connect(oscGain);
        oscGain.connect(audioCtx.destination);
        osc.start(now);
        osc.stop(now + 0.15);

        if (pullDist >= TRIGGER_PULL) {
          const snap = audioCtx.createOscillator();
          const snapGain = audioCtx.createGain();
          snap.type = 'sine';
          snap.frequency.setValueAtTime(turningOn ? 1800 : 1500, now + 0.02);
          snap.frequency.exponentialRampToValueAtTime(320, now + 0.06);
          snapGain.gain.setValueAtTime(0.35, now + 0.02);
          snapGain.gain.exponentialRampToValueAtTime(0.001, now + 0.065);
          snap.connect(snapGain);
          snapGain.connect(audioCtx.destination);
          snap.start(now + 0.02);
          snap.stop(now + 0.07);

          if (turningOn) {
            const hum = audioCtx.createOscillator();
            const humGain = audioCtx.createGain();
            hum.type = 'sine';
            hum.frequency.setValueAtTime(120, now + 0.05);
            humGain.gain.setValueAtTime(0.001, now);
            humGain.gain.linearRampToValueAtTime(0.06, now + 0.08);
            humGain.gain.exponentialRampToValueAtTime(0.001, now + 0.35);
            hum.connect(humGain);
            humGain.connect(audioCtx.destination);
            hum.start(now + 0.05);
            hum.stop(now + 0.38);
          }
        }
      } catch (error) {
        console.warn('AudioContext error:', error);
      }
    }

    function playColorSwitchSound() {
      if (!isSoundEnabled) return;
      try {
        initAudio();
        if (!audioCtx) return;
        const now = audioCtx.currentTime;
        const osc = audioCtx.createOscillator();
        const gain = audioCtx.createGain();
        osc.type = 'sine';
        osc.frequency.setValueAtTime(880, now);
        osc.frequency.exponentialRampToValueAtTime(1320, now + 0.05);
        gain.gain.setValueAtTime(0.12, now);
        gain.gain.exponentialRampToValueAtTime(0.001, now + 0.06);
        osc.connect(gain);
        gain.connect(audioCtx.destination);
        osc.start(now);
        osc.stop(now + 0.07);
      } catch { /* Audio is optional. */ }
    }

    function setLampState(targetState) {
      isOn = targetState;
      body.setAttribute('data-on', isOn ? 'true' : 'false');
      gsap.killTweensOf(['.bulb-glow-core', '.bulb-filament', '.svg-light-beam', '.ambient-glow', '.shade-reflector-on', loginCard, '#loginCard *']);
      gsap.set(['.svg-light-beam', '.ambient-glow', '.shade-reflector-on'], { clearProps: 'opacity,visibility' });
      const filament = $('.bulb-filament');
      const bulbGlow = $('.bulb-glow-core');

      if (isOn) {
        gsap.timeline()
          .to(filament, { stroke: '#fff', duration: 0.05 })
          .to(bulbGlow, { opacity: 0.95, duration: 0.1, ease: 'power2.out' });
        gsap.fromTo(loginCard, { y: 24, scale: 0.96, opacity: 0 }, { y: 0, scale: 1, opacity: 1, duration: 0.5, ease: 'power2.out' });
        gsap.fromTo('.card-header, .auth-tabs, .form-group, .options-row, .submit-btn',
          { y: 14, opacity: 0 }, { y: 0, opacity: 1, duration: 0.45, stagger: 0.04, ease: 'power2.out', delay: 0.08 });
      } else {
        gsap.set(bulbGlow, { opacity: 0, clearProps: 'opacity' });
        gsap.set(filament, { stroke: '#555', filter: 'none', clearProps: 'all' });
        gsap.to(loginCard, { y: 16, opacity: 0, scale: 0.96, duration: 0.22, ease: 'power2.in', onComplete: () => gsap.set(loginCard, { clearProps: 'all' }) });
        gsap.set(loginCard, { rotateX: 0, rotateY: 0 });
      }
    }

    function toggleLamp() {
      setLampState(!isOn);
    }

    function handleElasticRelease(curX, curY) {
      const pullDist = curY - REST_Y;
      if (pullDist >= TRIGGER_PULL) toggleLamp();
      playElasticPluckSound(pullDist, isOn);

      gsap.to(cordBead, {
        x: REST_X, y: REST_Y, duration: 1.15, ease: 'elastic.out(2.2, 0.16)',
        onUpdate: () => renderElasticString(gsap.getProperty(cordBead, 'x'), gsap.getProperty(cordBead, 'y')),
      });
      twangAmp = (curX - REST_X) * 0.4 + (pullDist * 0.3);
      twangStartTime = performance.now();
      const twang = { val: twangAmp };
      gsap.to(twang, { val: 0, duration: 0.9, ease: 'power2.out', onUpdate: () => { twangAmp = twang.val; } });
      gsap.to(shadeAssembly, { rotation: 0, duration: 0.7, ease: 'back.out(2.2)', transformOrigin: '215px 175px' });
    }

    function performSimulatedPull() {
      if (isSimulatingPull) return;
      isSimulatingPull = true;
      initAudio();
      gsap.to(cordBead, {
        y: REST_Y + 50, duration: 0.22, ease: 'power2.in',
        onUpdate: () => renderElasticString(REST_X, gsap.getProperty(cordBead, 'y')),
        onComplete: () => {
          handleElasticRelease(REST_X, REST_Y + 50);
          addTimer(() => { isSimulatingPull = false; }, 500);
        },
      });
      gsap.to(shadeAssembly, { rotation: 1.8, duration: 0.22, ease: 'power2.in', transformOrigin: '230px 188px' });
    }

    const onSoundToggle = () => {
      isSoundEnabled = !isSoundEnabled;
      $('.sound-on').classList.toggle('hidden', !isSoundEnabled);
      $('.sound-off').classList.toggle('hidden', isSoundEnabled);
      if (isSoundEnabled) initAudio();
    };
    const onColorClick = (event) => {
      const button = event.target.closest('.color-dot-btn');
      if (!button) return;
      const selectedColor = button.dataset.color;
      if (!selectedColor || selectedColor === currentColor) return;
      $$('.color-dot-btn').forEach((dot) => dot.classList.toggle('active', dot === button));
      currentColor = selectedColor;
      body.setAttribute('data-color', currentColor);
      activeParticleTheme = particleThemes[currentColor] || particleThemes.amber;
      playColorSwitchSound();
      if (isOn) gsap.fromTo('.svg-light-beam, .ambient-glow', { opacity: 0.65 }, { opacity: 1, duration: 0.45, ease: 'power1.out', onComplete: () => gsap.set(['.svg-light-beam', '.ambient-glow'], { clearProps: 'opacity,visibility' }) });
    };
    const onCordClick = () => performSimulatedPull();
    const onMouseMove = (event) => {
      if (!isOn) return;
      const rect = formStage.getBoundingClientRect();
      const x = event.clientX - rect.left - rect.width / 2;
      const y = event.clientY - rect.top - rect.height / 2;
      gsap.to(loginCard, { rotateX: -(y / rect.height) * 9, rotateY: (x / rect.width) * 9, duration: 0.5, ease: 'power1.out', transformPerspective: 900 });
    };
    const onMouseLeave = () => gsap.to(loginCard, { rotateX: 0, rotateY: 0, duration: 0.7, ease: 'power2.out' });

    if (lampApi) lampApi.current = { isOn: () => isOn, pull: performSimulatedPull };
    body.setAttribute('data-on', 'false');
    body.setAttribute('data-color', body.getAttribute('data-color') || 'amber');
    gsap.set(cordBead, { x: REST_X, y: REST_Y });
    renderElasticString(REST_X, REST_Y);

    soundToggle.addEventListener('click', onSoundToggle);
    $('.quick-controls').addEventListener('click', onColorClick);
    cordHit.addEventListener('click', onCordClick);
    formStage.addEventListener('mousemove', onMouseMove);
    formStage.addEventListener('mouseleave', onMouseLeave);

    const draggable = Draggable.create(cordBead, {
      type: 'x,y',
      bounds: { minY: REST_Y, maxY: REST_Y + MAX_STRETCH, minX: REST_X - 45, maxX: REST_X + 45 },
      cursor: 'grab', activeCursor: 'grabbing',
      onPress() { initAudio(); twangAmp = 0; },
      onDrag() {
        renderElasticString(this.x, this.y);
        const pullDist = this.y - REST_Y;
        gsap.set(shadeAssembly, { rotation: (pullDist / MAX_STRETCH) * 1.8, transformOrigin: '215px 175px' });
      },
      onRelease() { handleElasticRelease(this.x, this.y); },
    });

    const ctx = canvas.getContext('2d');
    let width = 0;
    let height = 0;
    const particles = [];
    const PARTICLE_COUNT = 60;
    const resizeCanvas = () => {
      const ratio = Math.min(window.devicePixelRatio || 1, 2);
      width = window.innerWidth;
      height = window.innerHeight;
      canvas.width = width * ratio;
      canvas.height = height * ratio;
      canvas.style.width = `${width}px`;
      canvas.style.height = `${height}px`;
      ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
    };
    class Particle {
      constructor() { this.reset(); }
      reset() {
        this.x = Math.random() * width;
        this.y = Math.random() * height;
        this.radius = Math.random() * 2 + 0.6;
        this.vx = (Math.random() - 0.4) * 0.35;
        this.vy = -Math.random() * 0.4 - 0.15;
        this.alpha = Math.random() * 0.6 + 0.2;
        this.pulseSpeed = Math.random() * 0.03 + 0.01;
        this.pulse = Math.random() * Math.PI;
      }
      update() {
        this.x += this.vx; this.y += this.vy; this.pulse += this.pulseSpeed;
        if (this.y < 0) this.y = height;
        if (this.x < 0) this.x = width;
        if (this.x > width) this.x = 0;
      }
      draw() {
        const alpha = (Math.sin(this.pulse) * 0.3 + 0.7) * this.alpha * (isOn ? 1 : 0.08);
        ctx.save(); ctx.beginPath(); ctx.arc(this.x, this.y, this.radius, 0, Math.PI * 2);
        ctx.fillStyle = `rgba(${activeParticleTheme.fill}, ${alpha})`;
        if (isOn) { ctx.shadowBlur = 7; ctx.shadowColor = `rgba(${activeParticleTheme.glow}, 0.5)`; }
        ctx.fill(); ctx.restore();
      }
    }
    resizeCanvas();
    for (let i = 0; i < PARTICLE_COUNT; i += 1) particles.push(new Particle());
    const renderParticles = () => {
      ctx.clearRect(0, 0, width, height);
      particles.forEach((particle) => { particle.update(); particle.draw(); });
      animationFrame = window.requestAnimationFrame(renderParticles);
    };
    renderParticles();
    window.addEventListener('resize', resizeCanvas);

    return () => {
      soundToggle.removeEventListener('click', onSoundToggle);
      $('.quick-controls')?.removeEventListener('click', onColorClick);
      cordHit.removeEventListener('click', onCordClick);
      formStage.removeEventListener('mousemove', onMouseMove);
      formStage.removeEventListener('mouseleave', onMouseLeave);
      window.removeEventListener('resize', resizeCanvas);
      window.cancelAnimationFrame(animationFrame);
      timers.forEach(window.clearTimeout);
      draggable.forEach((instance) => instance.kill());
      gsap.killTweensOf('*');
      if (audioCtx && audioCtx.state !== 'closed') audioCtx.close();
      body.setAttribute('data-on', 'false');
    };
    }, []);
}
