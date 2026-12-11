import json
import os
import sys
import time

from jube_api import JubeApi

HERE = os.path.dirname(os.path.abspath(__file__))
manifest = json.load(open(os.path.join(HERE, "..", "..", "Jube.Tests", "Migrations", "UpgradeStates", "client-manifest.json")))
api = JubeApi(sys.argv[1])
started = time.time()
while time.time() - started < 600:
    try:
        status = api.call("POST", "/api/Invoke/EntityAnalysisModel/ffffffff-ffff-ffff-ffff-ffffffffffff", {"a": 1},
                          api_key=manifest["users"]["zzclient.service"]["apiKey"])[0]
        if status == 404:
            break
    except OSError:
        pass
    time.sleep(3)
admin = JubeApi(sys.argv[1])
admin.sign_in("Administrator", manifest["users"]["Administrator"]["password"])
while time.time() - started < 600:
    entries = admin.call("GET", "/api/GetEntityAnalysisModelSynchronisationNodeStatusEntries")[1]
    if isinstance(entries, list) and entries and all(not e.get("synchronisationPending") and e.get("synchronisedDate") for e in entries):
        print("ready", round(time.time() - started))
        sys.exit(0)
    time.sleep(3)
print("not ready")
sys.exit(1)
