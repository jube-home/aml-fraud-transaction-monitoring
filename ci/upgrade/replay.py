import argparse
import json
import os
import sys

from jube_api import JubeApi

HERE = os.path.dirname(os.path.abspath(__file__))
MANIFEST = os.path.join(HERE, "..", "..", "Jube.Tests", "Migrations", "UpgradeStates", "client-manifest.json")
EXAMPLE_GUID = "90c425fd-101a-420b-91d1-cb7a24a969cc"


def sequence():
    payloads = sorted(f for f in os.listdir(os.path.join(HERE, "payloads")) if f.startswith("client-"))
    payloads += sorted(f for f in os.listdir(os.path.join(HERE, "payloads")) if f.startswith("example-") and f[8:10].isdigit())
    return payloads


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("base")
    parser.add_argument("label")
    parser.add_argument("--phase", choices=["first", "second", "all"], default="all")
    args = parser.parse_args()
    manifest = json.load(open(MANIFEST))
    client_guid = manifest["models"]["ZzClient Card Payments"]["model"]["guid"]
    api = JubeApi(args.base)
    api.api_key = manifest["users"]["zzclient.service"]["apiKey"]
    admin = JubeApi(args.base)
    admin.api_key = manifest["users"]["Administrator"]["apiKey"]
    out = os.environ.get("RESPONSES", os.path.join(HERE, "responses"))
    out = os.path.join(out, args.label)
    os.makedirs(out, exist_ok=True)
    names = sequence()
    span = {"first": range(0, 25), "second": range(25, 50), "all": range(0, 50)}[args.phase]
    for index in span:
        name = names[index]
        body = json.load(open(os.path.join(HERE, "payloads", name)))
        if name.startswith("client-"):
            status, result, headers = api.call("POST", f"/api/Invoke/EntityAnalysisModel/{client_guid}", body)
        else:
            status, result, headers = admin.call("POST", f"/api/Invoke/EntityAnalysisModel/{EXAMPLE_GUID}", body)
        with open(os.path.join(out, f"{index + 1:02d}.json"), "w") as handle:
            json.dump({"payload": name, "status": status, "headers": {k: v for k, v in headers.items()
                                                                       if k.lower() not in ("date", "content-length")},
                       "body": result}, handle, indent=1)
        print(index + 1, name, status, file=sys.stderr)


if __name__ == "__main__":
    main()
