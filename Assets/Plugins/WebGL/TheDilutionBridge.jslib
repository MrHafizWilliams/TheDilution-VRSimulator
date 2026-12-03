mergeInto(LibraryManager.library, {
  TheDilution_NotifyReady: function () {
    if (typeof window !== 'undefined' && typeof window.onUnityDigitalTwinReady === 'function') {
      window.onUnityDigitalTwinReady();
    }
  },
  TheDilution_NotifyEvent: function (eventTypePtr, payloadPtr) {
    var eventType = UTF8ToString(eventTypePtr);
    var payload = UTF8ToString(payloadPtr);
    if (typeof window !== 'undefined' && typeof window.onUnityDigitalTwinEvent === 'function') {
      window.onUnityDigitalTwinEvent(eventType, payload);
    }
  }
});
