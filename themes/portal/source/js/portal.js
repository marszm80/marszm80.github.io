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

  // ---------- Hero: 双作轮播（文案 / 数据 / 背景媒体 / CTA） ----------
  const heroEl = $('.hero');
  const heroTabs = $$('.hero-tab');
  const heroSlides = $$('.hero-slide-media');
  const heroStatsSets = $$('.hero-stats');
  const heroTitleCn = $('#heroTitleCn'), heroTitleEn = $('#heroTitleEn'), heroTagline = $('#heroTagline'), heroDesc = $('#heroDesc');
  const heroVol = $('#heroVol'), heroPrimary = $('#heroPrimary'), heroSecondary = $('#heroSecondary');
  const heroPrimaryLabel = $('#heroPrimaryLabel'), heroSecondaryLabel = $('#heroSecondaryLabel');
  const heroSideLeft = $('#heroSideLeft'), heroSideRight = $('#heroSideRight');
  const heroVideos = $$('.hero-video');
  const pickBtns = $$('.game-pick');
  const showcasePanels = $$('.showcase-panel');
  const showcaseWrap = $('#showcase');
  let heroIndex = 0, heroVisible = true, heroAutoTimer = 0, heroAutoStopped = false;

  // 顶部「进入游戏」下拉选择：所有入口（Hero 主按钮 / 导航 CTA）共用同一批菜单
  const pickMenus = $$('.game-pick-menu');
  const syncPickMenuCurrent = (slug) => {
    if (!slug) return;
    pickMenus.forEach((m) => $$('.gpm-item', m).forEach((a) => {
      a.classList.toggle('is-current', (a.dataset.gameSlug || '') === slug);
    }));
  };

  const animateStats = (scope) => {
    if (!scope) return;
    $$('.hstat b[data-count]', scope).forEach((el) => {
      const raw = el.getAttribute('data-count') || '';
      const target = parseInt(raw, 10);
      if (!isFinite(target) || reduceMotion) { el.textContent = raw; return; }
      const pad = /^0\d/.test(raw) ? raw.length : 0;
      const dur = 900, t0 = performance.now();
      const tick = (now) => {
        const p = Math.min(1, (now - t0) / dur);
        const eased = 1 - Math.pow(1 - p, 3);
        let v = String(Math.round(target * eased));
        if (pad) v = v.padStart(pad, '0');
        el.textContent = v;
        if (p < 1) requestAnimationFrame(tick); else el.textContent = raw;
      };
      requestAnimationFrame(tick);
    });
  };

  const setHeroVideo = () => {
    heroVideos.forEach((v, i) => {
      const slide = v.closest('.hero-slide-media');
      const active = slide && slide.classList.contains('active');
      if (i === heroIndex && active && heroVisible) { const p = v.play(); if (p && p.catch) p.catch(() => {}); }
      else { try { v.pause(); } catch (e) {} }
    });
  };

  const restartAnim = (el, cls) => {
    if (!el) return;
    el.classList.remove(cls);
    void el.offsetWidth;
    el.classList.add(cls);
  };

  // 根据所选作品切换下方介绍面板（#showcase）
  const setShowcase = (slug) => {
    if (!slug) return;
    pickBtns.forEach((b) => {
      const on = b.dataset.pick === slug;
      b.classList.toggle('active', on);
      b.setAttribute('aria-selected', on ? 'true' : 'false');
    });
    showcasePanels.forEach((p) => {
      const on = p.dataset.game === slug;
      p.classList.toggle('is-active', on);
      if (on) {
        $$('.reveal', p).forEach((el) => el.classList.add('in'));
        p.style.animation = 'none';
        void p.offsetWidth;
        p.style.animation = '';
      }
    });
    if (showcaseWrap) showcaseWrap.setAttribute('data-selected', slug);
  };

  const setHero = (idx, user, fromShowcase) => {
    if (!heroTabs.length) return;
    heroIndex = ((idx % heroTabs.length) + heroTabs.length) % heroTabs.length;
    const tab = heroTabs[heroIndex];
    const d = tab.dataset;
    heroTabs.forEach((t, i) => { const on = i === heroIndex; t.classList.toggle('active', on); t.setAttribute('aria-selected', on ? 'true' : 'false'); });
    heroSlides.forEach((s, i) => s.classList.toggle('active', i === heroIndex));
    heroStatsSets.forEach((s, i) => s.classList.toggle('active', i === heroIndex));
    if (heroEl) heroEl.setAttribute('data-hero-game', d.slug || '');
    if (heroTitleCn) { heroTitleCn.textContent = d.title || ''; heroTitleCn.setAttribute('data-text', d.title || ''); restartAnim(heroTitleCn, 'swap'); }
    restartAnim(heroTitleEn, 'hero-copy-swap');
    restartAnim(heroTagline, 'hero-copy-swap');
    restartAnim(heroDesc, 'hero-copy-swap');
    const setTxt = (el, val) => { if (el && val != null) el.textContent = val; };
    setTxt(heroTitleEn, d.titleEn); setTxt(heroTagline, d.tagline); setTxt(heroDesc, d.desc);
    setTxt(heroVol, d.vol);
    setTxt(heroPrimaryLabel, d.primaryLabel); setTxt(heroSecondaryLabel, d.secondaryLabel);
    if (heroPrimary && d.href && heroPrimary.tagName === 'A') heroPrimary.setAttribute('href', d.href);
    if (heroSecondary && d.secondary) heroSecondary.setAttribute('href', d.secondary);
    syncPickMenuCurrent(d.slug || '');
    setTxt(heroSideLeft, d.sideLeft); setTxt(heroSideRight, d.sideRight);
    animateStats(heroStatsSets[heroIndex]);
    setHeroVideo();
    if (!fromShowcase) setShowcase(d.slug || '');
    if (user) { heroAutoStopped = true; clearInterval(heroAutoTimer); }
  };

  const selectGame = (slug, scrollToShowcase) => {
    if (!slug) return;
    const hi = heroTabs.findIndex((t) => (t.dataset.slug || '') === slug);
    if (hi >= 0) setHero(hi, true, true);
    setShowcase(slug);
    if (scrollToShowcase && showcaseWrap) showcaseWrap.scrollIntoView({ behavior: reduceMotion ? 'auto' : 'smooth', block: 'start' });
  };

  if (heroTabs.length) {
    heroTabs.forEach((t, i) => t.addEventListener('click', () => setHero(i, true)));
    if (!reduceMotion && heroTabs.length > 1) {
      heroAutoTimer = setInterval(() => { if (!heroAutoStopped && !document.hidden && heroVisible) setHero(heroIndex + 1, false); }, 9000);
    }
    if ('IntersectionObserver' in window && heroEl) {
      new IntersectionObserver((entries) => { entries.forEach((en) => { heroVisible = en.isIntersecting; setHeroVideo(); }); }, { threshold: 0.05 }).observe(heroEl);
    }
    document.addEventListener('visibilitychange', setHeroVideo);
    setTimeout(() => animateStats(heroStatsSets[0]), 900);
    setHeroVideo();
  }

  // 作品档案切换条 / 卡片中的“先看看玩法” / 导航上的作品入口
  pickBtns.forEach((b) => b.addEventListener('click', () => {
    selectGame(b.dataset.pick, false);
  }));
  // 仅在首页（存在作品面板）劫持选作品链接；游戏页上的同名导航链接按普通链接跳回首页并带上 ?game=
  if (showcaseWrap && showcasePanels.length) {
    $$('[data-pick-game]').forEach((a) => a.addEventListener('click', (e) => {
      e.preventDefault();
      selectGame(a.dataset.pickGame, true);
    }));
  }
  $$('[data-scroll-target]').forEach((a) => a.addEventListener('click', (e) => {
    const part = a.dataset.scrollTarget;
    const panel = $('.showcase-panel.is-active');
    const el = panel ? $('[data-part="' + part + '"]', panel) : null;
    if (el) {
      e.preventDefault();
      el.scrollIntoView({ behavior: reduceMotion ? 'auto' : 'smooth', block: 'start' });
    }
  }));
  // 初始选中：?game=slug；或 hash 指向钢铁防线面板
  let initSlug = heroTabs[0] ? (heroTabs[0].dataset.slug || '') : '';
  try {
    const q = new URLSearchParams(window.location.search).get('game');
    if (q && heroTabs.some((t) => t.dataset.slug === q)) initSlug = q;
    else if (/^#tank/.test(window.location.hash)) initSlug = 'steel-vanguard';
    else if (/^#(worlds|arcade|control)/.test(window.location.hash)) initSlug = 'star-sugar-rush';
  } catch (e) {}
  if (initSlug) {
    const hi = heroTabs.findIndex((t) => (t.dataset.slug || '') === initSlug);
    if (hi >= 0) setHero(hi, false, true);
    setShowcase(initSlug);
  }

  // ---------- 顶部「进入游戏」下拉选择（Hero 主按钮 + 导航 CTA） ----------
  if (pickMenus.length) {
    const pickTriggers = $$('.game-pick-trigger');
    const setPickOpen = (trigger, menu, open) => {
      const wrap = trigger.closest('.hero-cta-select, .nav-cta-wrap');
      menu.hidden = !open;
      trigger.setAttribute('aria-expanded', open ? 'true' : 'false');
      trigger.classList.toggle('is-open', open);
      if (wrap) wrap.classList.toggle('is-open', open);
      if (open) {
        menu.classList.remove('open-up');
        const r = menu.getBoundingClientRect();
        if (r.bottom > window.innerHeight - 10 && trigger.closest('.hero-cta-select')) menu.classList.add('open-up');
      }
    };
    const closePickMenus = (except) => {
      pickTriggers.forEach((t) => {
        const m = document.getElementById(t.getAttribute('aria-controls') || '');
        if (m && m !== except && !m.hidden) setPickOpen(t, m, false);
      });
    };
    pickTriggers.forEach((btn) => {
      const menu = document.getElementById(btn.getAttribute('aria-controls') || '');
      if (!menu) return;
      btn.addEventListener('click', (e) => {
        e.preventDefault();
        e.stopPropagation();
        const willOpen = menu.hidden;
        closePickMenus(menu);
        setPickOpen(btn, menu, willOpen);
        if (willOpen && e.detail === 0) {
          const items = $$('.gpm-item', menu);
          const cur = items.find((a) => a.classList.contains('is-current')) || items[0];
          if (cur) cur.focus();
        }
      });
      btn.addEventListener('keydown', (e) => {
        if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
          e.preventDefault();
          if (menu.hidden) { closePickMenus(menu); setPickOpen(btn, menu, true); }
          const items = $$('.gpm-item', menu);
          if (items.length) items[e.key === 'ArrowDown' ? 0 : items.length - 1].focus();
        }
      });
      btn.setAttribute('aria-expanded', 'false');
    });
    pickMenus.forEach((menu) => {
      menu.addEventListener('keydown', (e) => {
        const items = $$('.gpm-item', menu);
        const idx = items.indexOf(document.activeElement);
        if (e.key === 'ArrowDown') { e.preventDefault(); items[(idx + 1) % items.length].focus(); }
        else if (e.key === 'ArrowUp') { e.preventDefault(); items[(idx - 1 + items.length) % items.length].focus(); }
        else if (e.key === 'Home') { e.preventDefault(); items[0].focus(); }
        else if (e.key === 'End') { e.preventDefault(); items[items.length - 1].focus(); }
        else if (e.key === 'Tab') { closePickMenus(null); }
      });
      $$('.gpm-item', menu).forEach((a) => a.addEventListener('click', () => closePickMenus(null)));
    });
    document.addEventListener('click', (e) => {
      if (!e.target.closest('.game-pick-menu') && !e.target.closest('.game-pick-trigger')) closePickMenus(null);
    });
    document.addEventListener('keydown', (e) => {
      if (e.key !== 'Escape') return;
      const open = pickMenus.find((m) => !m.hidden);
      if (!open) return;
      const trig = pickTriggers.find((t) => t.getAttribute('aria-controls') === open.id);
      closePickMenus(null);
      if (trig) trig.focus();
    });
    const curItem = $('.gpm-item.is-current', pickMenus[0]) || $('.gpm-item', pickMenus[0]);
    if (curItem) syncPickMenuCurrent(curItem.dataset.gameSlug || '');
    const initTab = heroTabs.find((t) => t.classList.contains('active'));
    if (initTab && initTab.dataset.slug) syncPickMenuCurrent(initTab.dataset.slug);
  }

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

  // ---------- Feature tabs（每个 [data-showcase] 独立：星糖飞车 / 钢铁防线） ----------
  const initShowcase = (root) => {
    const tabs = $$('.feature-tab', root);
    const thumbs = $$('.fs-thumb', root);
    const imgs = $$('.fs-img', root);
    const fsEn = $('.fs-en', root), fsTitle = $('.fs-title', root), fsIndex = $('.fs-index', root);
    if (!tabs.length) return;
    const data = tabs.map((tab) => {
      const body = $('.ft-body', tab) || tab;
      return { en: ($('small', body) || {}).textContent || '', title: ($('b', body) || {}).textContent || '' };
    });
    let current = 0, timer = 0;
    const schedule = () => {
      clearInterval(timer);
      if (reduceMotion || tabs.length < 2) return;
      timer = setInterval(() => set(current + 1, false), 7000);
    };
    const set = (idx, user) => {
      current = ((idx % tabs.length) + tabs.length) % tabs.length;
      tabs.forEach((t, i) => {
        const on = i === current;
        t.classList.toggle('active', on);
        t.setAttribute('aria-selected', on ? 'true' : 'false');
        if (on) {
          const bar = $('.ft-progress i', t);
          if (bar) { bar.style.animation = 'none'; void bar.offsetWidth; bar.style.animation = ''; }
        }
      });
      thumbs.forEach((t, i) => t.classList.toggle('active', i === current));
      imgs.forEach((img, i) => img.classList.toggle('active', i === current));
      const d = data[current] || {};
      if (fsEn) fsEn.textContent = d.en;
      if (fsTitle) fsTitle.textContent = d.title;
      if (fsIndex) fsIndex.textContent = String(current + 1).padStart(2, '0') + ' / ' + String(tabs.length).padStart(2, '0');
      if (user) schedule();
    };
    tabs.forEach((t, i) => t.addEventListener('click', () => set(i, true)));
    thumbs.forEach((t, i) => t.addEventListener('click', () => set(i, true)));
    root.addEventListener('pointerenter', () => clearInterval(timer));
    root.addEventListener('pointerleave', schedule);
    document.addEventListener('visibilitychange', () => { if (document.hidden) clearInterval(timer); else schedule(); });
    set(0, false);
    schedule();
  };
  $$('[data-showcase]').forEach(initShowcase);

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
