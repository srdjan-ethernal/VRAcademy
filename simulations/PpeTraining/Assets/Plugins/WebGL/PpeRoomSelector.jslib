mergeInto(LibraryManager.library, {
  PpeRoomState: function (room, editable, serbian) {
    if (window.vrAcademySetRoom) window.vrAcademySetRoom(room, !!editable, !!serbian);
  }
});
