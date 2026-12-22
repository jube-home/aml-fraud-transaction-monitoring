// HTTP sender script: counts every request ZAP sends, by who sent it (the initiator: importer, spider, active
// scanner, authentication), the method, the response status, how it was authenticated and which OpenAPI operation
// it landed on. write-evidence.js writes the counts out when the plan ends, and coverage.py turns them into the
// proof that every operation was attacked, and attacked while signed in. Nothing here changes a request.

var ScriptVars = Java.type("org.zaproxy.zap.extension.script.ScriptVars");
var ConcurrentHashMap = Java.type("java.util.concurrent.ConcurrentHashMap");
var LongAdder = Java.type("java.util.concurrent.atomic.LongAdder");
var Files = Java.type("java.nio.file.Files");
var Paths = Java.type("java.nio.file.Paths");
var Pattern = Java.type("java.util.regex.Pattern");

var counts = new ConcurrentHashMap();
ScriptVars.setGlobalCustomVar("jube.counts", counts);

// The first three requests answered with a server error, per method, operation and status: the evidence a 5xx
// needs to be traced, which a count alone does not give.
var errors = new ConcurrentHashMap();
ScriptVars.setGlobalCustomVar("jube.errors", errors);
var ArrayList = Java.type("java.util.concurrent.CopyOnWriteArrayList");

// operations.tsv: method, path template, and two regular expressions over the path, one holding each parameter to
// its declared type and one loose (see coverage.py). Indexed by the first two path segments so a request is
// matched against a handful of expressions, not all of them.
var operations = new ConcurrentHashMap();
var operationsFile = Paths.get("/zap/wrk/operations.tsv");
if (Files.exists(operationsFile)) {
  Files.readAllLines(operationsFile).forEach(function (line) {
    var fields = String(line).split("\t");
    if (fields.length < 4) return;
    var bucket = prefix(fields[1]) + " " + fields[0];
    if (!operations.containsKey(bucket)) operations.put(bucket, []);
    operations.get(bucket).push({ template: fields[1], exact: Pattern.compile(fields[2], Pattern.CASE_INSENSITIVE),
      loose: Pattern.compile(fields[3], Pattern.CASE_INSENSITIVE) });
  });
}

function prefix(path) {
  return String(path).split("/").slice(0, 3).join("/").toLowerCase();
}

function operation(method, path) {
  var candidates = operations.get(prefix(path) + " " + method);
  if (candidates) {
    for (var i = 0; i < candidates.length; i++) {
      if (candidates[i].exact.matcher(path).matches()) return candidates[i].template;
    }
    for (var j = 0; j < candidates.length; j++) {
      if (candidates[j].loose.matcher(path).matches()) return candidates[j].template;
    }
  }
  if (!operations.isEmpty()) return "(no operation)";
  return counts.size() < 20000 ? path : "(other)";
}

// The session cookies the application has issued, as ZAP saw them arrive. A request that carries an
// authentication-jwt the application never issued is the attack on the cookie itself (a condition appended, a
// character changed), which the application refuses with 401 by design: it is counted as "tampered", apart from
// "session", so that coverage.py reads a 401 to "session" as an identity that was really lost.
var issued = ConcurrentHashMap.newKeySet();
var sessionCookie = Pattern.compile("(?:^|;\\s*)authentication-jwt=([^;]*)");

function sendingRequest(msg, initiator, helper) {
}

function remember(msg) {
  var cookies = msg.getResponseHeader().getHeaderValues("Set-Cookie");
  for (var i = 0; i < cookies.size(); i++) {
    var found = sessionCookie.matcher(String(cookies.get(i)));
    if (found.find() && found.group(1).length > 0) issued.add(String(found.group(1)));
  }
}

function identity(header) {
  if (header.getHeader("X-API-KEY") != null) return "key";
  var cookie = header.getHeader("Cookie");
  if (cookie == null) return "none";
  var found = sessionCookie.matcher(String(cookie));
  if (!found.find()) return "none";
  return issued.isEmpty() || issued.contains(String(found.group(1))) ? "session" : "tampered";
}

function responseReceived(msg, initiator, helper) {
  var header = msg.getRequestHeader();
  var authenticated = identity(header);
  remember(msg);
  var method = String(header.getMethod()).toUpperCase();
  var path = String(header.getURI().getPath());
  var key = initiator + "\t" + method + "\t" + msg.getResponseHeader().getStatusCode() + "\t" + authenticated + "\t" +
    operation(method, path);
  counts.computeIfAbsent(key, function () { return new LongAdder(); }).increment();

  var status = msg.getResponseHeader().getStatusCode();
  if (status >= 500 && errors.size() < 500) {
    var samples = errors.computeIfAbsent(method + "\t" + operation(method, path) + "\t" + status,
      function () { return new ArrayList(); });
    if (samples.size() < 3) {
      samples.add([flat(header.getURI().toString(), 500), flat(msg.getRequestBody().toString(), 600),
        flat(msg.getResponseBody().toString(), 300)].join("\t"));
    }
  }
}

function flat(text, limit) {
  return String(text).replace(/\s+/g, " ").substring(0, limit);
}
