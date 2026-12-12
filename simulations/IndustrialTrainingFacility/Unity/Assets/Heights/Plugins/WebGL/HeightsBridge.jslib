mergeInto(LibraryManager.library, {
  FieldStationIndex: function(){return window.fieldLesson ? window.fieldLesson.zone : 0;},
  HeightsPublish: function(pointer) {
    if (window.heightsView) window.heightsView(JSON.parse(UTF8ToString(pointer)));
  },
  HeightsPin: function(x,y,visible) {
    if (window.heightsPin) window.heightsPin(x,y,!!visible);
  }
});
