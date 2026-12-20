mergeInto(LibraryManager.library, {
  M80_SmallScreen: function () {
    try {
      var coarse = window.matchMedia && window.matchMedia('(pointer: coarse)').matches;
      return (coarse || Math.min(window.innerWidth, window.innerHeight) <= 700) ? 1 : 0;
    } catch (err) { return 0; }
  },
  M80_IsTouch: function () {
    try { return (navigator.maxTouchPoints > 0 || (window.matchMedia && window.matchMedia('(pointer: coarse)').matches)) ? 1 : 0; } catch (err) { return 0; }
  }
});
