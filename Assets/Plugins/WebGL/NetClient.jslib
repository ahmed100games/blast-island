// Blast Island - browser WebSocket bridge for the WebGL client build.
mergeInto(LibraryManager.library, {
  BI_NetState: { ws: null, queue: [], open: false, failed: false },

  BI_Connect: function (urlPtr) {
    var st = window.BI_NetState ? window.BI_NetState : (window.BI_NetState = { ws: null, queue: [], open: false, failed: false });
    try {
      var url = UTF8ToString(urlPtr);
      var ws = new WebSocket(url);
      st.ws = ws; st.open = false; st.failed = false; st.queue = [];
      // every handler checks that this is still the current socket, so a late event from a
      // socket we already replaced cannot flip the state of the new one
      ws.onopen = function () { if (st.ws === ws) st.open = true; };
      ws.onerror = function () { if (st.ws === ws) st.failed = true; };
      ws.onclose = function () { if (st.ws === ws) st.open = false; };
      ws.onmessage = function (ev) { if (st.ws === ws && typeof ev.data === "string") st.queue.push(ev.data); };
    } catch (e) { st.failed = true; }
  },

  BI_IsOpen: function () { var st = window.BI_NetState; return st && st.open ? 1 : 0; },
  BI_HasFailed: function () { var st = window.BI_NetState; return st && st.failed ? 1 : 0; },

  BI_Send: function (msgPtr) {
    var st = window.BI_NetState;
    if (!st || !st.ws || !st.open) return;
    st.ws.send(UTF8ToString(msgPtr));
  },

  // returns the next queued message as a newly allocated string, or "" when empty
  BI_Poll: function () {
    var st = window.BI_NetState;
    var s = (st && st.queue.length > 0) ? st.queue.shift() : "";
    var sz = lengthBytesUTF8(s) + 1;
    var buf = _malloc(sz);
    stringToUTF8(s, buf, sz);
    return buf;
  },

  // frees a buffer returned by BI_Poll (avoids importing libc free into C#, which clashes in il2cpp)
  BI_FreePoll: function (ptr) { _free(ptr); }
});
