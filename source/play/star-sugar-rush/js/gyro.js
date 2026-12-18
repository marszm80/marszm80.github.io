// 星糖飞车 · 陀螺仪体感转向
// 仅在触屏 / 小屏设备上启用：一旦检测到可用的 DeviceOrientation 数据，就接管方向控制，
// 页面通过 body.gyro-active 隐藏左右方向键，只保留漂移 / 氮气 / 刹车。
// iOS 13+ 需要在用户手势中调用 DeviceOrientationEvent.requestPermission()。

export class GyroSteer {
  constructor(onChange) {
    this.onChange = onChange || (() => {});
    this.supported = typeof window !== 'undefined' && 'DeviceOrientationEvent' in window;
    this.needsPermission = false;
    this.permission = 'unknown'; // unknown | granted | denied
    this.listenerAdded = false;
    this.pending = false;
    this.active = false;
    this.attachTime = 0;
    this.eventCount = 0;
    this.lastEvent = 0;
    this.calibrating = true;
    this.samples = [];
    this.neutral = null;
    this.target = 0;
    this.steer = 0;
    this.rawTilt = 0;
    this.screenAngle = 0;
    this.mode = 'landscape'; // 仅用于展示/调试
    this._handler = this._onOrientation.bind(this);
  }

  /** 小屏 / 触屏设备判定（桌面端不启用体感） */
  isSmallScreen() {
    if (typeof window === 'undefined') return false;
    const coarse = window.matchMedia && window.matchMedia('(pointer: coarse)').matches;
    return coarse || Math.min(window.innerWidth, window.innerHeight) <= 600;
  }

  detectPermission() {
    this.needsPermission = this.supported && typeof window.DeviceOrientationEvent.requestPermission === 'function';
  }

  /** 在用户点击事件中调用。iOS 会弹权限框；安卓 / 其它设备直接开始监听。 */
  requestEnable() {
    if (!this.supported) return Promise.resolve(false);
    this.detectPermission();
    if (!this.needsPermission) {
      if (!this.listenerAdded) this._attach();
      return Promise.resolve(true);
    }
    if (this.permission === 'granted' || this.listenerAdded) {
      if (!this.listenerAdded) this._attach();
      return Promise.resolve(true);
    }
    if (this.pending) return Promise.resolve(false);
    this.pending = true;
    let p;
    try {
      p = window.DeviceOrientationEvent.requestPermission();
    } catch (err) {
      this.pending = false;
      this.permission = 'denied';
      this._fail();
      return Promise.resolve(false);
    }
    return Promise.resolve(p).then((res) => {
      this.pending = false;
      if (res === 'granted') {
        this.permission = 'granted';
        this._attach();
        this.calibrate();
        return true;
      }
      this.permission = 'denied';
      this._fail();
      return false;
    }).catch(() => {
      this.pending = false;
      this.permission = 'denied';
      this._fail();
      return Promise.resolve(false);
    });
  }

  /** 无需权限的设备在页面加载后自动监听；收不到事件会在超时后自动放弃。 */
  enableAuto() {
    if (!this.supported) return;
    this.detectPermission();
    if (!this.needsPermission && !this.listenerAdded) this._attach();
  }

  _attach() {
    if (this.listenerAdded) return;
    this.listenerAdded = true;
    this.attachTime = performance.now();
    this.calibrating = true;
    this.samples = [];
    this.neutral = null;
    this.target = 0;
    window.addEventListener('deviceorientation', this._handler, true);
  }

  _detach() {
    if (!this.listenerAdded) return;
    this.listenerAdded = false;
    try { window.removeEventListener('deviceorientation', this._handler, true); } catch (err) { /* ignore */ }
  }

  _setActive(on) {
    if (this.active === on) return;
    this.active = on;
    if (on) this.activeSince = performance.now();
    this.onChange(on, this);
  }

  _fail() {
    this._setActive(false);
    this._detach();
    this.target = 0;
    this.steer = 0;
  }

  _computeScreenAngle() {
    let a = 0;
    if (typeof screen !== 'undefined' && screen.orientation && typeof screen.orientation.angle === 'number') a = screen.orientation.angle;
    else if (typeof window.orientation === 'number') a = window.orientation;
    a = ((Number(a) % 360) + 360) % 360;
    // 部分内置浏览器 / 模拟器在横屏小窗下仍返回 0，按视口宽高兜底判断
    if ((a === 0 || a === 180) && window.innerWidth > window.innerHeight && window.innerWidth <= 1180) a = 90;
    return a;
  }

  _angleToTilt(angle, beta, gamma) {
    // 横屏：手机做“方向盘式”左右倾斜时 beta 变化最明显；竖屏：使用 gamma。
    if (angle === 90) return beta;
    if (angle === 270) return -beta;
    if (angle === 180) return -gamma;
    // angle 0：小屏横屏已在 _computeScreenAngle 里兜底成 90，这里就是竖屏
    return gamma;
  }

  _onOrientation(e) {
    if (e == null || (e.beta == null && e.gamma == null)) return;
    const beta = Number.isFinite(e.beta) ? e.beta : 0;
    const gamma = Number.isFinite(e.gamma) ? e.gamma : 0;
    const now = performance.now();
    this.eventCount++;
    this.lastEvent = now;
    this.screenAngle = this._computeScreenAngle();
    const tilt = this._angleToTilt(this.screenAngle, beta, gamma);
    this.rawTilt = tilt;
    this.mode = (this.screenAngle === 90 || this.screenAngle === 270) ? 'landscape' : 'portrait';

    // 取前 10 帧中位值作为“回正”基准，之后以相对倾斜角控制方向
    if (this.calibrating || this.neutral == null) {
      this.samples.push(tilt);
      if (this.samples.length > 12) this.samples.shift();
      const sorted = this.samples.slice().sort((a, b) => a - b);
      this.neutral = sorted[Math.floor(sorted.length / 2)];
      if (this.samples.length >= 10) this.calibrating = false;
    }
    let d = tilt - this.neutral;
    const dead = 3.2;
    if (Math.abs(d) <= dead) d = 0;
    else d -= Math.sign(d) * dead;
    const maxDeg = 19;
    this.target = Math.max(-1, Math.min(1, d / maxDeg));

    if (!this.active) this._setActive(true);
  }

  /** 重新把当前握持姿态设为“回正” */
  calibrate() {
    this.calibrating = true;
    this.samples = [];
    this.neutral = null;
    this.target = 0;
  }

  /** 每帧调用：平滑输出 -1..1，并处理“无传感器”超时 */
  update(dt) {
    if (this.listenerAdded && !this.active) {
      if (performance.now() - this.attachTime > 3600) this._fail();
    }
    if (!this.active) {
      this.steer += (0 - this.steer) * Math.min(1, dt * 8);
      this.target = 0;
      return this.steer;
    }
    const k = 1 - Math.exp(-dt * 11);
    this.steer += (this.target - this.steer) * k;
    if (Math.abs(this.steer) < 0.001) this.steer = 0;
    return this.steer;
  }

  /** 重置监听（测试 / 重新进入比赛时可用） */
  reset() {
    this._detach();
    this.active = false;
    this.target = 0;
    this.steer = 0;
    this.neutral = null;
    this.calibrating = true;
    this.samples = [];
    this.permission = 'unknown';
  }
}
