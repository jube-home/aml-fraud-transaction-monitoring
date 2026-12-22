// Standalone script, run as the last job before the reports: writes what ZAP did, as opposed to what it found.
//   requests.tsv   the counts count-requests.js kept: initiator, method, status, authentication, operation, count
//   errors.tsv     the first requests answered with a server error: method, operation, status, URL, request body,
//                  response body
//   rules.tsv      every active scan rule of every scan: id, name, strength, threshold, state, skip reason,
//                  requests sent, alerts raised, milliseconds
//   statistics.tsv ZAP's own statistics (spider URLs, authentication successes and failures and the rest)
// coverage.py reads the three and fails the pass when a rule was skipped or an operation was not attacked.

var ScriptVars = Java.type("org.zaproxy.zap.extension.script.ScriptVars");
var Control = Java.type("org.parosproxy.paros.control.Control");
var Files = Java.type("java.nio.file.Files");
var Paths = Java.type("java.nio.file.Paths");
var ArrayList = Java.type("java.util.ArrayList");

var loader = Control.getSingleton().getExtensionLoader();

function write(name, lines) {
  Files.write(Paths.get("/zap/wrk/" + name), lines);
  print("wrote " + lines.size() + " lines to " + name);
}

var requests = new ArrayList();
var counts = ScriptVars.getGlobalCustomVar("jube.counts");
if (counts != null) {
  counts.forEach(function (key, value) { requests.add(key + "\t" + value.sum()); });
}
write("requests.tsv", requests);

var errors = new ArrayList();
var samples = ScriptVars.getGlobalCustomVar("jube.errors");
if (samples != null) {
  samples.forEach(function (key, values) {
    values.forEach(function (value) { errors.add(key + "\t" + value); });
  });
}
write("errors.tsv", errors);

var rules = new ArrayList();
var scans = loader.getExtension("ExtensionActiveScan").getAllScans();
for (var s = 0; s < scans.size(); s++) {
  var scan = scans.get(s);
  var hosts = scan.getHostProcesses();
  for (var h = 0; h < hosts.size(); h++) {
    var host = hosts.get(h);
    var states = [["completed", host.getCompleted()], ["running", host.getRunning()], ["pending", host.getPending()]];
    states.forEach(function (state) {
      var plugins = state[1];
      for (var p = 0; p < plugins.size(); p++) {
        var plugin = plugins.get(p);
        var skipped = host.isSkipped(plugin);
        var reason = skipped ? String(host.getSkippedReason(plugin)) : "";
        var elapsed = plugin.getTimeStarted() != null && plugin.getTimeFinished() != null
          ? plugin.getTimeFinished().getTime() - plugin.getTimeStarted().getTime() : 0;
        rules.add([scan.getScanId(), plugin.getId(), plugin.getName(), plugin.getAttackStrength(),
          plugin.getAlertThreshold(), skipped ? "skipped" : state[0], reason.replace(/\s+/g, " "),
          host.getPluginRequestCount(plugin.getId()), host.getPluginStats(plugin.getId()).getAlertCount(),
          elapsed].join("\t"));
      }
    });
  }
}
write("rules.tsv", rules);

var statistics = new ArrayList();
var memory = loader.getExtension("ExtensionStats").getInMemoryStats();
if (memory != null) {
  memory.getStats("").forEach(function (key, value) { statistics.add("\t" + key + "\t" + value); });
  memory.getAllSiteStats("").forEach(function (site, values) {
    values.forEach(function (key, value) { statistics.add(site + "\t" + key + "\t" + value); });
  });
}
write("statistics.tsv", statistics);
