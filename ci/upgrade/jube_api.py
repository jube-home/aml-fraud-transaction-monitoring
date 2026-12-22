import json
import urllib.error
import urllib.request


class JubeApi:
    def __init__(self, base):
        self.base = base.rstrip("/")
        self.token = None
        self.api_key = None

    def sign_in(self, user, password, new_password=None):
        body = {"userName": user, "password": password}
        if new_password:
            body["newPassword"] = new_password
            body["repeatNewPassword"] = new_password
        status, result, _ = self.call("POST", "/api/Authentication/ByUserNamePassword", body, auth=False)
        if status != 200:
            raise RuntimeError(f"sign in {user}: {status} {result}")
        self.token = result["token"]
        return result

    def call(self, method, path, body=None, auth=True, raw=None, content_type="application/json", api_key=None):
        data = raw if raw is not None else (json.dumps(body).encode() if body is not None else None)
        request = urllib.request.Request(self.base + path, data=data, method=method)
        request.add_header("Origin", self.base)
        if data is not None:
            request.add_header("Content-Type", content_type)
        if api_key or self.api_key:
            request.add_header("X-API-KEY", api_key or self.api_key)
        elif auth and self.token:
            request.add_header("Authorization", "Bearer " + self.token)
        try:
            with urllib.request.urlopen(request, timeout=120) as response:
                text = response.read().decode("utf-8", "replace")
                return response.status, _parse(text), dict(response.headers)
        except urllib.error.HTTPError as error:
            text = error.read().decode("utf-8", "replace")
            return error.code, _parse(text), dict(error.headers)

    def ok(self, method, path, body=None):
        status, result, _ = self.call(method, path, body)
        if status not in (200, 201, 204):
            raise RuntimeError(f"{method} {path}: {status} {json.dumps(result)[:600]} body={json.dumps(body)[:600]}")
        return result


def _parse(text):
    try:
        return json.loads(text)
    except ValueError:
        return text
