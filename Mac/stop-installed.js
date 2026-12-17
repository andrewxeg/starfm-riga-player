// JavaScript for Automation, run by macOS /usr/bin/osascript.
// Quit only the app whose bundle path matches this installation.
ObjC.import('AppKit');
function run(argv) {
  var destination = argv[0];
  var apps = $.NSRunningApplication.runningApplicationsWithBundleIdentifier('local.starfm.riga.notifier');
  var targets = [];
  for (var i = 0; i < apps.count; i++) {
    var candidate = apps.objectAtIndex(i);
    if (ObjC.unwrap(candidate.bundleURL.path) === destination) targets.push(candidate);
  }
  for (var j = 0; j < targets.length; j++) targets[j].terminate;
  for (var retry = 0; retry < 60; retry++) {
    var stopped = true;
    for (var k = 0; k < targets.length; k++) if (!targets[k].isTerminated) stopped = false;
    if (stopped) return;
    delay(0.25);
  }
  throw new Error('StarFM Riga did not quit. Choose Quit from its menu-bar icon, then run setup again. The installed app has not been replaced.');
}

