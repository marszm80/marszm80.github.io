#!/usr/bin/env node
// Hexo 构建并同步到仓库根目录（GitHub Pages 从 main 根路径直接托管）
// 用法：npm run build
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const publicDir = path.join(root, 'public');

const hexoBin = path.join(root, 'node_modules', '.bin', process.platform === 'win32' ? 'hexo.cmd' : 'hexo');
// 先清缓存再生成，避免主题 / 数据文件改动后 Hexo 增量缓存未刷新
console.log('▸ hexo clean');
spawnSync(hexoBin, ['clean'], { cwd: root, stdio: 'ignore' });
console.log('▸ hexo generate');
const res = spawnSync(hexoBin, ['generate'], { cwd: root, stdio: 'inherit' });
if (res.status !== 0) {
  console.error('✗ hexo generate 失败');
  process.exit(res.status || 1);
}
if (!fs.existsSync(path.join(publicDir, 'index.html'))) {
  console.error('✗ public/index.html 不存在，构建失败');
  process.exit(1);
}

// 由 Hexo 生成的根目录产物（仅清理这些路径，Hexo 源码 / 工具 / Unity 工程保持不动）
const MANAGED = ['index.html', '404.html', 'games', 'play', 'css', 'js', 'images', 'videos', 'archives', 'tags', 'categories'];
for (const name of MANAGED) {
  const target = path.join(root, name);
  if (fs.existsSync(target)) fs.rmSync(target, { recursive: true, force: true });
}
const copyDir = (src, dst) => {
  fs.mkdirSync(dst, { recursive: true });
  for (const entry of fs.readdirSync(src, { withFileTypes: true })) {
    const s = path.join(src, entry.name), d = path.join(dst, entry.name);
    if (entry.isDirectory()) copyDir(s, d);
    else if (entry.isFile()) fs.copyFileSync(s, d);
  }
};
for (const entry of fs.readdirSync(publicDir, { withFileTypes: true })) {
  const s = path.join(publicDir, entry.name), d = path.join(root, entry.name);
  if (entry.isDirectory()) copyDir(s, d);
  else if (entry.isFile()) fs.copyFileSync(s, d);
}
console.log('✓ 已将 Hexo 产物同步到仓库根目录（GitHub Pages 可直接托管）');
