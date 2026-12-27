#!/usr/bin/env python3
"""Provision the identities ZAP scans with, through the application's own API, signed in as the Administrator
whose cookie authenticate.sh left in cookies.txt.

  scan-credentials.py provision

Writes scan-identity.json: the attacking identity (Administrator role, an API key and a password) and the
restricted identity (a role with no permissions). Any failure is fatal: a scan with weaker credentials than it
claims would report a pass over a surface it never reached.
"""

import json
import os
import re
import secrets
import sys
import time
import urllib.error
import urllib.request

BaseUrl = os.environ["BaseUrl"]

IdentityFile = "scan-identity.json"


def call(method, path, token=None, body=None):
    data = None if body is None else json.dumps(body).encode()
    request = urllib.request.Request(BaseUrl + path, data=data, method=method)
    request.add_header("Accept", "application/json")
    if data is not None:
        request.add_header("Content-Type", "application/json")
        request.add_header("Origin", BaseUrl)
    if token:
        request.add_header("Cookie", "authentication-jwt=" + token)
    try:
        with urllib.request.urlopen(request) as response:
            raw = response.read().decode()
            return response.status, raw, response.headers
    except urllib.error.HTTPError as error:
        return error.code, error.read().decode(), error.headers


def decoded(raw):
    try:
        return json.loads(raw) if raw.strip() else {}
    except json.JSONDecodeError:
        return {}


def expect(method, path, token=None, body=None, what=""):
    status, raw, headers = call(method, path, token, body)
    if status != 200:
        raise RuntimeError(f"{what or method + ' ' + path} returned HTTP {status}: {raw[:400]}")
    return decoded(raw), headers


def mask(value):
    if value:
        print("::add-mask::" + value)


def strong_password():
    while True:
        candidate = "Zap!" + secrets.token_hex(8) + "Aa9"
        if not re.search(r"(.)\1{2,}", candidate):
            return candidate


def cookie_from(headers):
    for value in headers.get_all("Set-Cookie") or []:
        found = re.match(r"authentication-jwt=([^;]+)", value)
        if found and found.group(1):
            return found.group(1)
    return None


def jwt_from_jar(path="cookies.txt"):
    with open(path) as handle:
        found = re.search(r"authentication-jwt\s+(\S+)", handle.read())
    if not found:
        raise RuntimeError(f"{path} holds no authentication-jwt cookie")
    return found.group(1)


def sign_in(user_name, password, new_password=None):
    body = {"userName": user_name, "password": password}
    if new_password:
        body["newPassword"] = new_password
        body["repeatNewPassword"] = new_password
    status, raw, headers = call("POST", "/api/Authentication/ByUserNamePassword", body=body)
    if status != 200:
        raise RuntimeError(f"Sign-in as {user_name} returned HTTP {status}: {raw[:400]}")
    jwt = cookie_from(headers)
    if not jwt:
        raise RuntimeError(f"Sign-in as {user_name} issued no authentication-jwt cookie")
    mask(jwt)
    return jwt


def mint_api_key(token, user_registry_id, user_name):
    created, _ = expect("POST", "/api/UserRegistryApiKey", token=token, body={
        "userRegistryId": user_registry_id,
        "name": "ZAP DAST",
        "description": "Ephemeral key minted for the ZAP scan",
    }, what="Minting the API key")
    api_key = created.get("apiKeyDisplay")
    if not api_key:
        raise RuntimeError("The API key response carried no plaintext key")
    mask(api_key)
    print(f"Minted an API key for {user_name} (UserRegistry id {user_registry_id})")
    return api_key


def await_api_key(api_key, user_name, seconds=120):
    began = time.monotonic()
    attempts = 0
    while True:
        attempts += 1
        request = urllib.request.Request(BaseUrl + "/api/Me", headers={"X-API-KEY": api_key,
                                                                       "Accept": "application/json"})
        try:
            with urllib.request.urlopen(request) as response:
                me = json.load(response)
            break
        except urllib.error.HTTPError as error:
            waited = time.monotonic() - began
            if error.code != 401:
                raise RuntimeError(f"Reading {user_name} by its API key returned HTTP {error.code}: "
                                   f"{error.read().decode()[:400]}")
            if waited >= seconds:
                raise RuntimeError(f"The API key minted for {user_name} was still refused (HTTP 401) after "
                                   f"{attempts} attempts over {waited:.0f} seconds; the application's API key "
                                   f"cache reloads every minute, so this is not the cache lagging")
        time.sleep(0.5)
    waited = time.monotonic() - began
    if attempts > 1:
        print(f"The API key for {user_name} was refused (HTTP 401) until the application's API key cache took it "
              f"up: accepted at attempt {attempts}, after {waited:.1f} seconds")
    else:
        print(f"The API key for {user_name} was accepted at the first attempt")
    return me


def find_user(token, user_name):
    users, _ = expect("GET", "/api/UserRegistry", token=token, what="Listing users")
    for user in users:
        if str(user.get("name", "")).casefold() == user_name.casefold():
            return user
    return None


def create_user(administrator_token, user_name, role_guid):
    expect("POST", "/api/UserRegistry", token=administrator_token, body={
        "name": user_name,
        "roleRegistryGuid": role_guid,
        "email": f"{user_name}@dast.invalid",
        "active": True,
        "wirePasswordHash": False,
    }, what=f"Creating {user_name}")

    created = find_user(administrator_token, user_name)
    if created is None:
        raise RuntimeError(f"{user_name} was created but is not listed")

    issued, _ = expect("POST", "/api/UserRegistry/SetPassword", token=administrator_token,
                       body={"id": created["id"], "wirePasswordHash": False},
                       what=f"Issuing {user_name} a temporary password")
    temporary = issued.get("password")
    if not temporary:
        raise RuntimeError(f"No temporary password was issued for {user_name}")
    mask(temporary)

    password = strong_password()
    mask(password)
    token = sign_in(user_name, temporary, password)
    return created["id"], password, token


def provision():
    administrator_token = jwt_from_jar()
    mask(administrator_token)

    administrator = find_user(administrator_token, "Administrator")
    if administrator is None:
        raise RuntimeError("No Administrator row in /api/UserRegistry")

    administrator_me, _ = expect("GET", "/api/Me", token=administrator_token, what="Reading the Administrator")
    administrator_tenant = administrator_me["tenantRegistryId"]
    suffix = secrets.token_hex(4)

    # The attacking identity: every permission, but not the seeded Administrator, whose UserRegistry id 1 is what
    # the scanner tries first in every {id} and would delete or lock out.
    # It has a role of its own beside the Administrator's: in the landlord tenant every role holds every
    # permission, and a role nothing else uses is one the attack has no seeded example of to switch off.
    scan_name = "zap-dast-" + suffix
    scan_role, _ = expect("POST", "/api/RoleRegistry", token=administrator_token, body={
        "name": scan_name,
        "description": "The ZAP scan attacks as this role",
        "active": True,
    }, what="Creating the scan identity's role")
    scan_id, scan_password, scan_token = create_user(administrator_token, scan_name, scan_role["guid"])
    me, _ = expect("GET", "/api/Me", token=scan_token, what="Reading the scan identity")
    if not me.get("landlord") or len(me.get("permissions", [])) < len(administrator_me["permissions"]):
        raise RuntimeError("The scan identity holds fewer permissions than the Administrator")
    api_key = mint_api_key(scan_token, scan_id, scan_name)
    if await_api_key(api_key, scan_name).get("userName") != scan_name:
        raise RuntimeError("The scan identity's API key is not that identity")

    # A model answers only callers whose role is allocated to it, whatever else they may do; without this the
    # invoke pass would attack a 403.
    models, _ = expect("GET", "/api/EntityAnalysisModel", token=administrator_token, what="Listing the models")
    for model in models:
        expect("POST", "/api/EntityAnalysisModelRole", token=administrator_token,
               body={"entityAnalysisModelGuid": model["guid"], "roleRegistryGuid": scan_role["guid"]},
               what=f"Allocating the scan identity's role to the model {model['name']}")
    # The engine learns of the allocation at its next synchronisation; wait until a transaction is answered.
    probe = next(model for model in models if model.get("entryPayloadLocationTypeId") == 1)
    for _ in range(60):
        request = urllib.request.Request(
            BaseUrl + "/api/Invoke/EntityAnalysisModel/" + probe["guid"], method="POST",
            data=json.dumps({"AccountId": "zap-probe", "TxnId": "zap-probe",
                             "TxnDateTime": "2018-08-19T21:41:37.330"}).encode(),
            headers={"X-API-KEY": api_key, "Content-Type": "application/json"})
        try:
            with urllib.request.urlopen(request) as response:
                if response.status == 200:
                    break
        except urllib.error.HTTPError:
            pass
        time.sleep(5)
    else:
        raise RuntimeError("The engine did not let the scan identity invoke a model within five minutes")
    print(f"Provisioned {scan_name} (UserRegistry id {scan_id}) in a role of its own with "
          f"{len(me['permissions'])} permissions")

    # The restricted identity: a tenant of its own and a role holding no permission at all. Every user of the
    # landlord tenant holds every permission whatever its role, so only a second tenant restricts anything. What
    # this identity can reach beyond access-allowed.tsv is broken access control or a tenant boundary that leaks.
    tenant, _ = expect("POST", "/api/TenantRegistry", token=administrator_token, body={
        "name": "zap-dast-" + suffix,
        "description": "The ZAP access pass signs in to this tenant",
        "active": True,
    }, what="Creating the restricted tenant")

    def enter(tenant_registry_id):
        expect("PUT", "/api/UserInTenant", token=administrator_token,
               body={"user": "Administrator", "tenantRegistryId": tenant_registry_id},
               what=f"Moving the Administrator to tenant {tenant_registry_id}")

    restricted_name = "zap-dast-none-" + suffix
    enter(tenant["id"])
    try:
        role, _ = expect("POST", "/api/RoleRegistry", token=administrator_token, body={
            "name": restricted_name,
            "description": "Holds no permission: the ZAP access pass signs in with it",
            "active": True,
        }, what="Creating the role without permissions")
        restricted_id, restricted_password, restricted_token = create_user(administrator_token, restricted_name,
                                                                           role["guid"])
        restricted_key = mint_api_key(administrator_token, restricted_id, restricted_name)
    finally:
        enter(administrator_tenant)

    me, _ = expect("GET", "/api/Me", token=restricted_token, what="Reading the restricted identity")
    if me.get("permissions") or me.get("landlord") or me.get("tenantRegistryId") != tenant["id"]:
        raise RuntimeError(f"The restricted identity is not restricted: {me}")
    # The access pass presents the key, not a session: a state-changing request of a cookie session is refused
    # for want of an antiforgery token before the permission is ever looked at, which would prove nothing.
    by_key = await_api_key(restricted_key, restricted_name)
    if by_key.get("permissions") or by_key.get("userName") != restricted_name:
        raise RuntimeError(f"The restricted identity's API key is not that identity: {by_key}")
    print(f"Provisioned {restricted_name} (UserRegistry id {restricted_id}) in tenant {tenant['id']}, in a role "
          f"without permissions")

    with open(IdentityFile, "w") as handle:
        json.dump({
            "scan": {"userName": scan_name, "password": scan_password, "userRegistryId": scan_id,
                     "roleName": scan_name, "roleGuid": scan_role["guid"], "apiKeyName": "ZAP DAST",
                     "apiKey": api_key},
            "restricted": {"userName": restricted_name, "password": restricted_password,
                           "userRegistryId": restricted_id, "apiKey": restricted_key},
        }, handle)
    os.chmod(IdentityFile, 0o600)


if __name__ == "__main__":
    if sys.argv[1:] != ["provision"]:
        sys.exit("usage: scan-credentials.py provision")
    provision()
