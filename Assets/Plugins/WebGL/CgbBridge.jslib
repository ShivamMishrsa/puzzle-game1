// WebGL only: shares the player's progress with the landing page (same site, localStorage).
// Android / editor builds never include this file.
mergeInto(LibraryManager.library, {
  CgbSaveProgress: function (level, total, worldPtr) {
    try {
      localStorage.setItem("cgb_progress", JSON.stringify({ level: level, total: total, world: UTF8ToString(worldPtr), t: Date.now() }));
    } catch (e) { }
  }
});
