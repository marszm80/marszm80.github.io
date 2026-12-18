// 星糖飞车 · Kenney CC0 粒子贴图加载器
// 贴图来自 Kenney.nl 的免费 Particle Pack（CC0），运行时按粒子颜色做缓存染色，
// 如果贴图尚未加载完成或加载失败，渲染器会自动退回程序化绘制。

const BASE = 'assets/kenney/particles/';
const GROUPS = {
  spark: ['spark_01', 'spark_02', 'spark_03', 'spark_04', 'spark_05'],
  star: ['star_01', 'star_02', 'star_03', 'star_04', 'star_05'],
  smoke: ['smoke_01', 'smoke_02', 'smoke_03', 'smoke_04', 'smoke_05', 'smoke_06'],
  flame: ['flame_01', 'flame_02', 'flame_03', 'flame_04'],
  magic: ['magic_01', 'magic_02'],
  flare: ['flare_01'],
  circle: ['circle_01', 'circle_02'],
};

class KenneyParticles {
  constructor() {
    this.images = {};
    this.tinted = new Map();
    this.names = [];
    this.loadedCount = 0;
    this.ready = false;
    this.failed = false;
    this._started = false;
  }

  load() {
    if (this._started || typeof Image === 'undefined') return;
    this._started = true;
    for (const list of Object.values(GROUPS)) for (const n of list) this.names.push(n);
    let alive = 0;
    for (const name of this.names) {
      const img = new Image();
      img.decoding = 'async';
      img.onload = () => {
        alive++;
        this.loadedCount++;
        this.images[name] = img;
        if (alive === this.names.length) this.ready = true;
      };
      img.onerror = () => {
        this.loadedCount++;
        if (this.loadedCount === this.names.length) this.failed = alive === 0;
      };
      img.src = BASE + name + '.png';
    }
  }

  namesFor(group) { return GROUPS[group] || []; }

  /** 取（并按需生成）着色后的贴图 canvas；颜色为 css 颜色字符串 */
  tintedCanvas(group, variant, color) {
    const list = GROUPS[group];
    if (!list || !list.length) return null;
    const name = list[((variant % list.length) + list.length) % list.length];
    const img = this.images[name];
    if (!img || !img.complete || !img.naturalWidth) return null;
    const key = name + '|' + color;
    let cv = this.tinted.get(key);
    if (cv) return cv;
    const w = img.naturalWidth, h = img.naturalHeight;
    cv = document.createElement('canvas');
    cv.width = w; cv.height = h;
    const ctx = cv.getContext('2d');
    ctx.drawImage(img, 0, 0);
    ctx.globalCompositeOperation = 'source-in';
    ctx.fillStyle = color;
    ctx.fillRect(0, 0, w, h);
    this.tinted.set(key, cv);
    return cv;
  }
}

export const kenney = new KenneyParticles();
