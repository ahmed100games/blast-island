// Blast Island - Phase 2 client transport. Wraps the browser WebSocket (jslib) on
// WebGL; on other platforms it reports unavailable so callers stay offline.
using System;
using System.Runtime.InteropServices;

namespace BlastIsland.Net {
    public static class NetClient {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BI_Connect(string url);
        [DllImport("__Internal")] static extern int BI_IsOpen();
        [DllImport("__Internal")] static extern int BI_HasFailed();
        [DllImport("__Internal")] static extern void BI_Send(string msg);
        [DllImport("__Internal")] static extern IntPtr BI_Poll();
#endif

        public static void Connect(string url) {
#if UNITY_WEBGL && !UNITY_EDITOR
            BI_Connect(url);
#endif
        }
        public static bool IsOpen {
            get {
#if UNITY_WEBGL && !UNITY_EDITOR
                return BI_IsOpen() == 1;
#else
                return false;
#endif
            }
        }
        public static bool HasFailed {
            get {
#if UNITY_WEBGL && !UNITY_EDITOR
                return BI_HasFailed() == 1;
#else
                return false;
#endif
            }
        }
        public static void Send(string msg) {
#if UNITY_WEBGL && !UNITY_EDITOR
            BI_Send(msg);
#endif
        }
        // next queued server message, or null
        public static string Poll() {
#if UNITY_WEBGL && !UNITY_EDITOR
            var p = BI_Poll();
            if (p == IntPtr.Zero) return null;
            var s = Marshal.PtrToStringUTF8(p);
            // jslib _malloc'd this buffer; BI_FreePoll releases it JS-side (importing libc free clashes in il2cpp)
            BI_FreePoll(p);
            return string.IsNullOrEmpty(s) ? null : s;
#else
            return null;
#endif
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BI_FreePoll(IntPtr p);
#endif
    }
}
