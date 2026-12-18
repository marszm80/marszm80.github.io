mergeInto(LibraryManager.library, {
  M80_GyroInit: function () {
    if (typeof window === 'undefined' || window.__m80gyro) return;
    var g = window.__m80gyro = { active: false, listening: false, neutral: null, samples: [], target: 0, steer: 0, count: 0 };
    g.angle = function () {
      var a = 0;
      if (typeof screen !== 'undefined' && screen.orientation && typeof screen.orientation.angle === 'number') a = screen.orientation.angle;
      else if (typeof window.orientation === 'number') a = window.orientation;
      a = ((Number(a) % 360) + 360) % 360;
      if ((a === 0 || a === 180) && window.innerWidth > window.innerHeight && window.innerWidth <= 1180) a = 90;
      return a;
    };
    g.onOri = function (e) {
      if (!e || (e.beta == null && e.gamma == null)) return;
      g.count++;
      if (!g.active) { g.active = true; g.neutral = null; g.samples = []; }
      var a = g.angle();
      var beta = Number.isFinite(e.beta) ? e.beta : 0;
      var gamma = Number.isFinite(e.gamma) ? e.gamma : 0;
      var tilt = (a === 90) ? beta : (a === 270) ? -beta : (a === 180) ? -gamma : gamma;
      if (g.neutral == null || g.samples.length < 10) {
        g.samples.push(tilt);
        var s = g.samples.slice().sort(function (x, y) { return x - y; });
        g.neutral = s[Math.floor(s.length / 2)];
      }
      var d = tilt - g.neutral;
      var dead = 3.2;
      if (Math.abs(d) <= dead) d = 0; else d = d - (d > 0 ? dead : -dead);
      g.target = Math.max(-1, Math.min(1, d / 19));
    };
    g.attach = function () {
      if (g.listening) return;
      g.listening = true;
      window.addEventListener('deviceorientation', g.onOri, true);
    };
    g.req = function () {
      try {
        if (typeof DeviceOrientationEvent !== 'undefined' && typeof DeviceOrientationEvent.requestPermission === 'function') {
          DeviceOrientationEvent.requestPermission().then(function (r) { if (r === 'granted') g.attach(); }).catch(function () {});
        } else { g.attach(); }
      } catch (err) { g.attach(); }
    };
    g.req();
    window.addEventListener('pointerdown', function () { if (!g.listening) g.req(); }, { passive: true });
  },
  M80_GyroAvailable: function () {
    var g = window.__m80gyro;
    return (g && g.active && g.listening) ? 1 : 0;
  },
  M80_GyroSteer: function () {
    var g = window.__m80gyro;
    if (!g) return 0;
    g.steer += (g.target - g.steer) * 0.22;
    return g.steer;
  },
  M80_SmallScreen: function () {
    try {
      var coarse = window.matchMedia && window.matchMedia('(pointer: coarse)').matches;
      return (coarse || Math.min(window.innerWidth, window.innerHeight) <= 700) ? 1 : 0;
    } catch (err) { return 0; }
  },
  M80_GyroCalibrate: function () {
    var g = window.__m80gyro;
    if (g) { g.neutral = null; g.samples = []; g.target = 0; g.steer = 0; }
  }
});
