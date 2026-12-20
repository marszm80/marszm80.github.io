/* global hexo */
// 数据驱动：根据 source/_data/games.yml 为每部游戏生成 /games/<slug>/ 页面与 404 页
hexo.extend.generator.register('portal-games', function (locals) {
  // Hexo 8 直接把 site locals 作为参数传入（data 在 locals.data 上）
  // Hexo 8 直接把 site locals 作为参数传入（data 在 locals.data 上）
  const siteData = (locals && locals.data) || (locals && locals.site && locals.site.data) || {};
  const games = (siteData.games || []).filter((g) => g && g.slug).slice().sort((a, b) => (a.order || 99) - (b.order || 99));
  const routes = games.map((game) => ({
    path: `games/${game.slug}/index.html`,
    layout: ['game'],
    data: {
      game, games,
      title: `${game.title} ${game.en} · MARSZM80 GAMES`,
      description: game.summary || '',
      ogImage: game.backdrop || game.cover || '',
    },
  }));
  routes.push({ path: '404.html', layout: ['404'], data: { games } });
  return routes;
});
