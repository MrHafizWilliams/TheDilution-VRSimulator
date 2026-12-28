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
  },
  TheDilution_SpeakText: function (textPtr) {
    try {
      var text = UTF8ToString(textPtr);
      if (typeof window !== 'undefined' && 'speechSynthesis' in window && text) {
        window.speechSynthesis.cancel();
        var utter = new SpeechSynthesisUtterance(text);
        utter.rate = 1.02;
        utter.pitch = 1.0;
        utter.volume = 0.9;
        window.speechSynthesis.speak(utter);
      }
    } catch (e) {}
  }
});
