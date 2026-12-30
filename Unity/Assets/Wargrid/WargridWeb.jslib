mergeInto(LibraryManager.library, {
    WebAction: function(command) { window.WargridNet.action(command); },
    WebReceive: function(ptr, capacity) {
        var msg = window.WargridNet.queue.shift();
        if (!msg) return 0;
        if (msg.length > capacity) return -1;
        HEAPU8.set(msg, ptr);
        return msg.length;
    },
    SendWeb: function(ptr, size) {
        window.WargridNet.send(HEAPU8.subarray(ptr,ptr+size));
    }
});
