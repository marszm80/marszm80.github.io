/* MARSZM80 GAMES · portal interactions */
(function () {
  'use strict';
  const $ = (s, r) => (r || document).querySelector(s);
  const $$ = (s, r) => Array.from((r || document).querySelectorAll(s));
  const reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  const finePointer = window.matchMedia && window.matchMedia('(hover: hover) and (pointer: fine)').matches;

  // ---------- Boot ----------
  const boot = $('#boot');
  const hideBoot = () => { if (boot) boot.classList.add('done'); };
  window.addEventListener('load', () => setTimeout(hideBoot, 360));
  setTimeout(hideBoot, 3200);

  // ---------- Nav / scroll ----------
  const nav = $('#siteNav');
  const navLinks = $('#navLinks');
  const burger = $('#navBurger');
  const progress = $('#scrollProgress');
  const onScroll = () => {
    const y = window.scrollY || document.documentElement.scrollTop;
    if (nav) nav.classList.toggle('scrolled', y > 24);
    const h = document.documentElement.scrollHeight - window.innerHeight;
    if (progress) progress.style.width = (h > 0 ? Math.min(100, (y / h) * 100) : 0) + '%';
  };
  window.addEventListener('scroll', onScroll, { passive: true });
  onScroll();

  const setMenu = (open) => {
    if (!navLinks || !burger) return;
    navLinks.classList.toggle('open', open);
    burger.classList.toggle('open', open);
    burger.setAttribute('aria-expanded', open ? 'true' : 'false');
    document.body.style.overflow = open ? 'hidden' : '';
  };
  if (burger) {
    burger.addEventListener('click', () => setMenu(!navLinks.classList.contains('open')));
    $$('a', navLinks).forEach((a) => a.addEventListener('click', () => setMenu(false)));
    document.addEventListener('keydown', (e) => { if (e.key === 'Escape') setMenu(false); });
    document.addEventListener('click', (e) => {
      if (!navLinks.classList.contains('open')) return;
      if (!navLinks.contains(e.target) && !burger.contains(e.target)) setMenu(false);
    });
  }

  // ---------- Reveal on scroll ----------
  const revealEls = $$('.reveal');
  if ('IntersectionObserver' in window && !reduceMotion) {
    const io = new IntersectionObserver((entries) => {
      entries.forEach((en) => {
        if (en.isIntersecting) { en.target.classList.add('in'); io.unobserve(en.target); }
      });
    }, { threshold: 0.1, rootMargin: '0px 0px -5% 0px' });
    revealEls.forEach((el) => io.observe(el));
  } else {
    revealEls.forEach((el) => el.classList.add('in'));
  }

  // ---------- Hero video ----------
  const heroVideo = $('#heroVideo');
  if (heroVideo) {
    const tryPlay = () => { const p = heroVideo.play(); if (p && p.catch) p.catch(() => {}); };
    tryPlay();
    document.addEventListener('pointerdown', tryPlay, { once: true });
    if ('IntersectionObserver' in window) {
      const hio = new IntersectionObserver((entries) => {
        entries.forEach((en) => {
          if (en.isIntersecting) tryPlay(); else { try { heroVideo.pause(); } catch (e) {} }
        });
      }, { threshold: 0.05 });
      const hero = $('.hero');
      if (hero) hio.observe(hero);
    }
  }

  // ---------- Count-up numbers ----------
  const counters = $$('.hstat b[data-count]');
  const animateCount = (el) => {
    const raw = el.getAttribute('data-count') || '';
    const target = parseInt(raw, 10);
    if (!isFinite(target)) { el.textContent = raw; return; }
    const pad = /^0\d/.test(raw) ? raw.length : 0;
    const dur = 1200, t0 = performance.now();
    const tick = (now) => {
      const p = Math.min(1, (now - t0) / dur);
      const eased = 1 - Math.pow(1 - p, 3);
      let v = String(Math.round(target * eased));
      if (pad) v = v.padStart(pad, '0');
      el.textContent = v;
      if (p < 1) requestAnimationFrame(tick); else el.textContent = raw;
    };
    requestAnimationFrame(tick);
  };
  if (counters.length && !reduceMotion) setTimeout(() => counters.forEach(animateCount), 900);

  // ---------- Film cards: hover video preview ----------
  if (finePointer && !reduceMotion) {
    $$('.film-card').forEach((card) => {
      const media = $('.film-media', card); const video = $('.film-video', media);
      if (!media || !video) return;
      let timer = 0;
      const start = () => {
        timer = setTimeout(() => {
          try { video.currentTime = 0; } catch (e) {}
          const p = video.play();
          if (p && p.then) p.then(() => media.classList.add('playing')).catch(() => {});
          else media.classList.add('playing');
        }, 320);
      };
      const stop = () => {
        clearTimeout(timer);
        media.classList.remove('playing');
        try { video.pause(); video.currentTime = 0; } catch (e) {}
      };
      media.addEventListener('pointerenter', start);
      media.addEventListener('pointerleave', stop);
      media.addEventListener('focus', start);
      media.addEventListener('blur', stop);
    });
  }

  // ---------- Feature tabs (arcade) ----------
  const featureTabs = $$('.feature-tab');
  const featureThumbs = $$('.fs-thumb');
  const shots = $$('.fs-img');
  const fsEn = $('#fsEn'), fsTitle = $('#fsTitle'), fsIndex = $('#fsIndex');
  const featureData = featureTabs.map((tab) => {
    const body = $('.ft-body', tab) || tab;
    return { en: ($('small', body) || {}).textContent || '', title: ($('b', body) || {}).textContent || '' };
  });
  let autoTimer = 0, current = 0;
  const setFeature = (idx, user) => {
    if (!featureTabs.length) return;
    current = ((idx % featureTabs.length) + featureTabs.length) % featureTabs.length;
    featureTabs.forEach((t, i) => {
      const on = i === current;
      t.classList.toggle('active', on);
      t.setAttribute('aria-selected', on ? 'true' : 'false');
      if (on) { // 重新触发进度条动画
        const bar = $('.ft-progress i', t);
        if (bar) { bar.style.animation = 'none'; void bar.offsetWidth; bar.style.animation = ''; }
      }
    });
    featureThumbs.forEach((t, i) => t.classList.toggle('active', i === current));
    shots.forEach((img, i) => img.classList.toggle('active', i === current));
    const d = featureData[current] || {};
    if (fsEn) fsEn.textContent = d.en;
    if (fsTitle) fsTitle.textContent = d.title;
    if (fsIndex) fsIndex.textContent = String(current + 1).padStart(2, '0') + ' / ' + String(featureTabs.length).padStart(2, '0');
    if (user) scheduleFeature();
  };
  const scheduleFeature = () => {
    clearInterval(autoTimer);
    if (reduceMotion || featureTabs.length < 2) return;
    autoTimer = setInterval(() => setFeature(current + 1), 7000);
  };
  featureTabs.forEach((t, i) => t.addEventListener('click', () => setFeature(i, true)));
  featureThumbs.forEach((t, i) => t.addEventListener('click', () => setFeature(i, true)));
  if (featureTabs.length) {
    scheduleFeature();
    const arcade = $('.arcade-section');
    if (arcade) {
      arcade.addEventListener('pointerenter', () => clearInterval(autoTimer));
      arcade.addEventListener('pointerleave', () => scheduleFeature());
    }
    document.addEventListener('visibilitychange', () => { if (document.hidden) clearInterval(autoTimer); else scheduleFeature(); });
  } else {
    // 首页没有章节数据时（例如其它页面）不做处理
  }

  // ---------- Phone gyro demo ----------
  const phone = $('#phoneMock'), pmBar = $('#pmBar'), pmKart = $('.pm-kart');
  if (phone && !reduceMotion) {
    const gyroCard = phone.closest('.gyro-card');
    let target = 0, cur = 0, pointerActive = false, visible = true, raf = 0;
    const setPointer = (e) => {
      const r = gyroCard.getBoundingClientRect();
      const x = (e.clientX - (r.left + r.width / 2)) / (r.width / 2);
      target = Math.max(-1, Math.min(1, x * 1.25));
    };
    if (gyroCard) {
      gyroCard.addEventListener('pointermove', (e) => { if (finePointer) { pointerActive = true; setPointer(e); } });
      gyroCard.addEventListener('pointerleave', () => { pointerActive = false; });
    }
    if ('IntersectionObserver' in window) {
      new IntersectionObserver((entries) => { entries.forEach((en) => { visible = en.isIntersecting; }); }, { threshold: 0.05 }).observe(phone);
    }
    const loop = (now) => {
      raf = requestAnimationFrame(loop);
      if (!visible) return;
      const want = pointerActive ? target : Math.sin(now * 0.0011) * 0.82;
      cur += (want - cur) * 0.08;
      phone.style.transform = 'translateX(' + (cur * 10).toFixed(2) + 'px) rotate(' + (-4 + cur * 7).toFixed(2) + 'deg)';
      if (pmBar) pmBar.style.width = (50 + cur * 42).toFixed(1) + '%';
      if (pmKart) pmKart.style.transform = 'translateX(-50%) translateX(' + (cur * 13).toFixed(2) + 'px) rotate(' + (cur * 11).toFixed(2) + 'deg)';
    };
    raf = requestAnimationFrame(loop);
  }

  // ---------- Magnet buttons ----------
  if (finePointer && !reduceMotion) {
    $$('[data-magnet]').forEach((btn) => {
      btn.addEventListener('pointermove', (e) => {
        const r = btn.getBoundingClientRect();
        const x = (e.clientX - (r.left + r.width / 2)) / r.width;
        const y = (e.clientY - (r.top + r.height / 2)) / r.height;
        btn.style.transform = 'translate(' + (x * 8).toFixed(1) + 'px,' + (y * 6 - 2).toFixed(1) + 'px)';
      });
      btn.addEventListener('pointerleave', () => { btn.style.transform = ''; });
    });
  }

  // ---------- Game page ----------
  const frame = $('#gameFrame');
  const shell = $('#playerShell');
  if (frame && shell) {
    const ready = () => shell.classList.add('ready');
    frame.addEventListener('load', () => setTimeout(ready, 180));
    // iframe 可能早于脚本加载完成，不能只依赖 load 事件；短暂兜底后交给游戏自身的加载层
    setTimeout(ready, 900);
    // 全屏
    const fsBtn = $('#btnFullscreen');
    if (fsBtn) {
      const label = fsBtn.innerHTML;
      // iPhone Safari 不支持对 div 请求全屏：隐藏无效按钮，避免用户反复点按无反应
      const fsSupported = !!(document.fullscreenEnabled || document.webkitFullscreenEnabled || shell.requestFullscreen || shell.webkitRequestFullscreen);
      if (!fsSupported) fsBtn.style.display = 'none';
      const onFsChange = () => {
        const on = document.fullscreenElement === shell || document.fullscreenElement === frame;
        fsBtn.innerHTML = on ? '<span class="fs-ico" aria-hidden="true">⛶</span> 退出全屏' : label;
        setTimeout(() => window.dispatchEvent(new Event('resize')), 220);
      };
      fsBtn.addEventListener('click', () => {
        if (document.fullscreenElement) {
          if (document.exitFullscreen) document.exitFullscreen().catch(() => {});
        } else {
          const fn = shell.requestFullscreen || shell.webkitRequestFullscreen;
          if (fn) { try { const p = fn.call(shell); if (p && p.catch) p.catch(() => {}); } catch (e) {} }
          else if (frame.requestFullscreen) { try { frame.requestFullscreen(); } catch (e) {} }
        }
      });
      document.addEventListener('fullscreenchange', onFsChange);
      // 全屏时让 iframe 内部也收到尺寸变化
      document.addEventListener('fullscreenchange', () => setTimeout(() => window.dispatchEvent(new Event('resize')), 260));
    }
  }
})();
