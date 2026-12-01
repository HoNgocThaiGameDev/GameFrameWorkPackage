// Browser storage for WebGLSaveWrapper. Key prefixing happens in C#.
// Every call is guarded: localStorage throws in sandboxed iframes, some private modes,
// and when the quota is full. An exception here would otherwise abort the wasm module.
var NebulaSaveLibrary = {
    NebulaSave_IsAvailable: function () {
        try {
            var storage = window.localStorage;
            var probe = "__nebula_save_probe__";
            storage.setItem(probe, "1");
            storage.removeItem(probe);
            return 1;
        } catch (e) {
            console.warn("[WebGL Save] localStorage unavailable: " + e);
            return 0;
        }
    },

    NebulaSave_Read: function (keyPtr) {
        try {
            var value = window.localStorage.getItem(UTF8ToString(keyPtr));
            if (value === null) return null;
            var size = lengthBytesUTF8(value) + 1;
            var buffer = _malloc(size);
            stringToUTF8(value, buffer, size);
            return buffer;
        } catch (e) {
            console.warn("[WebGL Save] read failed: " + e);
            return null;
        }
    },

    NebulaSave_Write: function (keyPtr, dataPtr) {
        try {
            window.localStorage.setItem(UTF8ToString(keyPtr), UTF8ToString(dataPtr));
            return 1;
        } catch (e) {
            console.warn("[WebGL Save] write failed: " + e);
            return 0;
        }
    },

    NebulaSave_Remove: function (keyPtr) {
        try {
            window.localStorage.removeItem(UTF8ToString(keyPtr));
        } catch (e) {
            console.warn("[WebGL Save] remove failed: " + e);
        }
    }
};

mergeInto(LibraryManager.library, NebulaSaveLibrary);
