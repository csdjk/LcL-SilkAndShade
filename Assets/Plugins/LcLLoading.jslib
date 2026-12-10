mergeInto(LibraryManager.library, {
  LcLViewerTouchMouse: function () {
    return Module['canvas']['viewerTouchMouse'] ? 1 : 0;
  },
  LcLTrackHemRelease: function (active) {
    var canvas = Module['canvas'];
    if (!active) {
      if (canvas.viewerHemMouseUp) window.removeEventListener('mouseup', canvas.viewerHemMouseUp, true);
      canvas.viewerHemRelease = null;
      return;
    }
    canvas.viewerHemRelease = null;
    if (!canvas.viewerHemMouseUp) {
      canvas.viewerHemMouseUp = function (event) {
        if (event.button !== 0 || canvas.viewerHemRelease) return;
        var rect = canvas.getBoundingClientRect();
        if (rect.width && rect.height) canvas.viewerHemRelease = [
          (event.clientX - rect.left) / rect.width, (rect.bottom - event.clientY) / rect.height
        ];
      };
    }
    window.addEventListener('mouseup', canvas.viewerHemMouseUp, true);
  },
  LcLReadHemRelease: function (x, y) {
    var point = Module['canvas'].viewerHemRelease;
    if (!point) return 0;
    HEAPF32[x >> 2] = point[0];
    HEAPF32[y >> 2] = point[1];
    return 1;
  },
  LcLReducedMotion: function () {
    return window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 1 : 0;
  },
  LcLDownloadViewerPng: function (data, length, name) {
    var url, link;
    try {
      var png = new Blob([HEAPU8.slice(data, data + length)], { type: 'image/png' });
      url = URL.createObjectURL(png);
      link = document.createElement('a');
      link.href = url;
      link.download = UTF8ToString(name);
      document.body.appendChild(link);
      link.click();
      return 1;
    } catch (error) {
      console.error('Could not download screenshot', error);
      return 0;
    } finally {
      if (link) link.remove();
      if (url) setTimeout(function () { URL.revokeObjectURL(url); }, 30000);
    }
  },
  LcLCreatorLinksVisible: function (visible) {
    if (window.viewerCreatorLinks) window.viewerCreatorLinks.setVisible(visible !== 0);
  },
  LcLSceneReady: function () {
    if (window.brandLoading) window.brandLoading.ready();
    if (window.viewerCreatorLinks) window.viewerCreatorLinks.ready();
  }
});
