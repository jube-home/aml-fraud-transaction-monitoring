#!/usr/bin/env python3
"""Split the live OpenAPI document (swagger.json) into the documents the ZAP passes import.

  split-openapi.py

  zap-openapi-application-<n>.json   every operation not named below, in ZAP_APPLICATION_SHARDS documents of
                                     equal attack weight (parameters and body fields), one machine each
  zap-models.json                    the guids of the seeded JSON and XML models, for the invoke pass
  zap-openapi-invoke.json            /api/Invoke, which the invoke pass sends real transactions to (plans/invoke.yaml)
                                     and which is in this document only so that coverage can hold it to them
  zap-openapi-administration.json    the operations that can delete or lock out the scanning identity itself, and
                                     the switch that holds the platform
  zap-openapi-authentication.json    /api/Authentication, attacked once by API key and once by session cookie
  zap-openapi-all.json               everything, for the access pass

Before the split the document is seeded from the running application (signed in with the scan identity's API
key): every collection that lists rows lends one of them to the operations beside it, as the example for an
{id} or {guid} in the path, for a query parameter named after it, and for the body of its POST and PUT. ZAP sends
examples as given, so the attack starts from a request the application accepts and reaches the code behind the
validation, where a generated id of 10 and a body of "string" would be turned away at the door. The rows of the
scan identity itself are never lent, so the attack does not begin by editing its own user or role. A {guid} in the
path that no collection lends a row for is given a well formed guid of no row, so the request matches its route and
meets the endpoint's permission gate, where a value that is not a guid is turned away by the router as not found.

Fails if the documents together do not hold exactly the operations the application offers, so an operation
cannot fall between passes. Schema names are rewritten to the characters OpenAPI allows: the application names
its generic schemas with the CLR type name, which ZAP's parser rejects as an error.
"""

import collections
import json
import os
import re
import sys
import urllib.error
import urllib.request
import uuid

methods = {"get", "put", "post", "delete", "options", "head", "patch", "trace"}
shards = int(os.environ.get("ZAP_APPLICATION_SHARDS", "1"))
authentication_prefix = "/api/Authentication"
invoke_prefix = "/api/Invoke"

self_curtailing = [
    (re.compile(r"^/api/UserRegistry/SetPassword$", re.IGNORECASE), {"post"}),
    (re.compile(r"^/api/UserRegistry/RevokeTokens(/\{[^}]+\})?$", re.IGNORECASE), {"post"}),
    (re.compile(r"^/api/UserRegistry/\{[^}]+\}$", re.IGNORECASE), {"delete"}),
    (re.compile(r"^/api/UserRegistryApiKey/\{[^}]+\}$", re.IGNORECASE), {"delete"}),
    (re.compile(r"^/api/PlatformHold$", re.IGNORECASE), {"put"}),
]
# A held platform answers 503 to everything but the hold itself, so a scan that holds it attacks nothing from then
# on. ZAP builds a body from the schema when the document gives no example, and its boolean is true: the example
# says false, so the request the attack starts from releases the platform and never holds it.
platform_hold = "/api/PlatformHold"

with open("swagger.json") as handle:
    text = handle.read()

names = json.loads(text).get("components", {}).get("schemas", {})
renamed, taken = {}, set(names)
for name in names:
    if not re.fullmatch(r"[a-zA-Z0-9.\-_]+", name):
        clean = re.sub(r"_+", "_", re.sub(r"[^a-zA-Z0-9.\-_]", "_", re.sub(r", [^\]]*\]\]", "", name))).strip("_")
        while clean in taken:
            clean += "_"
        taken.add(clean)
        renamed[name] = clean
for name, clean in renamed.items():
    quoted = json.dumps(name)[1:-1]
    text = text.replace(f'"#/components/schemas/{quoted}"', f'"#/components/schemas/{clean}"')
    text = text.replace(f'"{quoted}":', f'"{clean}":')
if renamed:
    print(f"Renamed {len(renamed)} schema names OpenAPI does not allow (generic CLR type names).")

document = json.loads(text)
paths = document.get("paths", {})
if not paths:
    sys.exit("The OpenAPI document declares no paths - nothing to scan.")


with open("scan-identity.json") as handle:
    identity = json.load(handle)["scan"]
protected = {str(identity[key]).casefold() for key in ("userName", "roleName", "roleGuid", "apiKeyName")}


all_rows = {}


def listed(path):
    request = urllib.request.Request(os.environ["BaseUrl"] + path, headers={
        "X-API-KEY": identity["apiKey"], "Accept": "application/json"})
    try:
        with urllib.request.urlopen(request, timeout=60) as response:
            rows = json.loads(response.read().decode() or "null")
    except (urllib.error.URLError, json.JSONDecodeError, TimeoutError):
        return None
    if not isinstance(rows, list):
        return None
    rows = [row for row in rows if isinstance(row, dict) and "id" in row
            and not protected & {str(value).casefold() for value in row.values() if isinstance(value, (str, int))}]
    if rows:
        all_rows[resource(path)] = rows
    return rows[-1] if rows else None


def resource(path):
    return path.split("/")[2].casefold() if path.startswith("/api/") and len(path.split("/")) > 2 else ""


# One row per collection. First GET /api/<Resource> where it answers a list with no required parameter, then,
# twice over so that a grandchild is reached through its parent, GET /api/<Resource>/By<Parent>Id/{id} (or Guid)
# with the row its parent lent.
rows = {}
for path, item in paths.items():
    get = item.get("get")
    if not get or "{" in path or path.rstrip("/").count("/") != 2:
        continue
    if any(parameter.get("required") for parameter in get.get("parameters", [])):
        continue
    row = listed(path)
    if row:
        rows[resource(path)] = row

by_parent = re.compile(r"/api/(\w+)/By(\w+?)(Id|Guid)/\{\w+\}/?")
for _ in range(2):
    for path, item in paths.items():
        match = by_parent.fullmatch(path)
        if not match or "get" not in item or resource(path) in rows:
            continue
        if any(p.get("required") and p.get("in") != "path" for p in item["get"].get("parameters", [])):
            continue
        parent = rows.get(match.group(2).casefold())
        if parent and parent.get(match.group(3).lower()) is not None:
            row = listed(re.sub(r"\{\w+\}", str(parent[match.group(3).lower()]), path))
            if row:
                rows[resource(path)] = row

# The models the invoke pass sends transactions to: the first whose entry is read by JSON path and the first read
# by XPath.
models = {}
for model in sorted(all_rows.get("entityanalysismodel", []), key=lambda row: row["id"]):
    models.setdefault({1: "json", 2: "xml"}.get(model.get("entryPayloadLocationTypeId")), model["guid"])
if "json" not in models or "xml" not in models:
    sys.exit(f"The application holds no JSON model or no XML model to send transactions to: {models}")
with open("zap-models.json", "w") as handle:
    json.dump({"json": models["json"], "xml": models["xml"]}, handle)

# A {placeholder} in a path that no parameter declares is an error to ZAP's parser, which fails the import. The
# application leaves the placeholders of /api/Invoke undeclared; declare them so the document parses.
declared = 0
for path, item in paths.items():
    for method, operation in item.items():
        if method.lower() not in methods:
            continue
        known = {p.get("name") for p in item.get("parameters", []) + operation.get("parameters", [])
                 if p.get("in") == "path"}
        for name in re.findall(r"\{(\w+)\}", path):
            if name not in known:
                operation.setdefault("parameters", []).append({
                    "name": name, "in": "path", "required": True, "schema": {"type": "string"},
                    "example": models["json"] if name.lower() == "guid" else "true"})
                declared += 1
if declared:
    print(f"Declared {declared} path parameters the document uses without declaring.")

seeded = collections.Counter()
for path, item in paths.items():
    own = rows.get(resource(path))
    for method, operation in item.items():
        if method.lower() not in methods:
            continue
        for parameter in operation.get("parameters", []):
            name = parameter.get("name", "")
            match = re.fullmatch(r"(.*?)(id|guid)", name, re.IGNORECASE)
            row = (rows.get(match.group(1).casefold()) if match.group(1) else own) if match else None
            value = row.get(match.group(2).lower()) if row else None
            if value is not None:
                parameter["example"] = value
                seeded[parameter.get("in", "parameter")] += 1
            elif parameter.get("in") == "path" and parameter.get("schema", {}).get("format") == "uuid" \
                    and "example" not in parameter:
                parameter["example"] = str(uuid.uuid5(uuid.NAMESPACE_URL, f"{path}#{name}"))
                seeded["uuid path"] += 1
        content = operation.get("requestBody", {}).get("content", {})
        if "application/json" in content:
            # The MessagePack form of a body reaches the same handler through MessagePackRequestMiddleware; ZAP
            # can only build and attack the JSON form, so that is the one the pass document offers.
            content.pop("application/x-msgpack", None)
            if own and method.lower() in ("post", "put") and path.rstrip("/").count("/") == 2:
                content["application/json"]["example"] = own
                seeded["body"] += 1
hold_body = paths.get(platform_hold, {}).get("put", {}).get("requestBody", {}).get("content", {})
if "application/json" not in hold_body:
    sys.exit(f"PUT {platform_hold} takes no JSON body: the example that keeps the scan from holding the platform "
             f"has nowhere to go.")
hold_body["application/json"]["example"] = {"held": False, "reason": "ZAP"}
print(f"Seeded from {len(rows)} collections: " + ", ".join(f"{count} {kind} examples" for kind, count in seeded.items()))
if not rows:
    sys.exit("No collection lent a row: the scan identity cannot read the application, or it holds no data.")


def weight(item, operation):
    parameters = len(item.get("parameters", [])) + len(operation.get("parameters", []))
    fields = 0
    for content in operation.get("requestBody", {}).get("content", {}).values():
        schema = content.get("schema", {})
        reference = schema.get("$ref", "").rsplit("/", 1)[-1]
        schema = document.get("components", {}).get("schemas", {}).get(reference, schema)
        fields = max(fields, len(schema.get("properties", {})))
    return 1 + parameters + fields


def assign(store, path, item, operations):
    entry = store.setdefault(path, {k: v for k, v in item.items() if k.lower() not in methods})
    for operation in operations:
        entry[operation] = item[operation]


application = [{} for _ in range(shards)]
loads = [0] * shards
administration, authentication, invoke, everything = {}, {}, {}, {}
weighted = []
offered = 0
for path, item in paths.items():
    operations = [k for k in item if k.lower() in methods]
    offered += len(operations)
    assign(everything, path, item, operations)
    if path.startswith(authentication_prefix):
        assign(authentication, path, item, operations)
        continue
    if path.startswith(invoke_prefix):
        assign(invoke, path, item, operations)
        continue
    curtailing = sorted({operation for pattern, applies_to in self_curtailing if pattern.match(path)
                         for operation in operations if operation.lower() in applies_to})
    if curtailing:
        assign(administration, path, item, curtailing)
    for operation in operations:
        if operation not in curtailing:
            weighted.append((weight(item, item[operation]), path, operation))

for size, path, operation in sorted(weighted, reverse=True):
    lightest = loads.index(min(loads))
    loads[lightest] += size
    assign(application[lightest], path, paths[path], [operation])


def count(phase_paths):
    return sum(len([k for k in item if k.lower() in methods]) for item in phase_paths.values())


def write(name, phase_paths):
    phase = dict(document)
    phase["paths"] = phase_paths
    phase["servers"] = [{"url": os.environ["BaseUrl"]}]
    with open(name, "w") as handle:
        json.dump(phase, handle)
    print(f"{name}: {len(phase_paths)} paths, {count(phase_paths)} operations")
    return count(phase_paths)


scanned = sum(write(f"zap-openapi-application-{index + 1}.json", shard) for index, shard in enumerate(application))
scanned += write("zap-openapi-administration.json", administration)
scanned += write("zap-openapi-authentication.json", authentication)
scanned += write("zap-openapi-invoke.json", invoke)
write("zap-openapi-all.json", everything)

if scanned != offered or count(everything) != offered:
    sys.exit(f"The passes cover {scanned} of the {offered} operations the document offers - refusing to scan "
             f"an incomplete surface.")
if min(count(shard) for shard in application) == 0 or not administration or not authentication or not invoke:
    sys.exit("A pass document holds no operations: the application's routes or this script's patterns changed.")

print(f"All {offered} operations across {len(paths)} paths are covered, none excluded.")
