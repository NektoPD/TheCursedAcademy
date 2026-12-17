mergeInto(LibraryManager.library, {
  AcademyDevice__deps: ['$stringToNewUTF8'],
  AcademyDevice: function () { return stringToNewUTF8(window.academy.device); },
  AcademyMuted: function () { return window.academy.muted ? 1 : 0; },
  AcademyGameplay: function (playing) {
    var sdk = window.academy.sdk;
    if (!sdk) return;
    try {
      if (playing) sdk.game.gameplayStart();
      else sdk.game.gameplayStop();
    } catch (error) { console.warn("CrazyGames gameplay", error); }
  },
  AcademyLoad__deps: ['$stringToNewUTF8'],
  AcademyLoad: function () {
    var state = window.academy;
    state.writable = false;
    if (!state.sdk) return 0;
    try {
      var save = state.sdk.data.getItem("academy.progress.v1");
      state.writable = true;
      return save === null ? 0 : stringToNewUTF8(save);
    } catch (error) {
      console.warn("CrazyGames Data unavailable. Check Progress Save in the portal.", error);
      return 0;
    }
  },
  AcademySave: function (json) {
    var state = window.academy;
    if (!state.writable) return;
    try { state.sdk.data.setItem("academy.progress.v1", UTF8ToString(json)); }
    catch (error) { console.warn("CrazyGames save failed", error); }
  }
});
