import hashlib, json, os, sys, threading, unittest, urllib.request, urllib.error
from http.server import ThreadingHTTPServer
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
os.environ["AIO_ADMIN_PASSWORD_HASH"] = hashlib.sha256(b"test-pw").hexdigest()
import server

def call(port, path, body=None, cookie=None, token=None):
    req = urllib.request.Request(f"http://127.0.0.1:{port}{path}",
        data=json.dumps(body).encode() if body is not None else None,
        headers={"Content-Type": "application/json",
                 **({"Cookie": cookie} if cookie else {}),
                 **({"Authorization": "Bearer " + token} if token else {})},
        method="POST" if body is not None else "GET")
    try:
        with urllib.request.urlopen(req, timeout=5) as r:
            return r.status, json.loads(r.read()), r.headers.get("Set-Cookie", "")
    except urllib.error.HTTPError as e:
        return e.code, json.loads(e.read()), ""

class ServerTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.srv = ThreadingHTTPServer(("127.0.0.1", 0), server.Handler)
        cls.port = cls.srv.server_address[1]
        threading.Thread(target=cls.srv.serve_forever, daemon=True).start()
    @classmethod
    def tearDownClass(cls): cls.srv.shutdown()

    def test_flow(self):
        p = self.port
        self.assertEqual(call(p, "/api/admin/state")[0], 401)
        self.assertEqual(call(p, "/api/admin/login", {"password": "wrong"})[0], 401)
        st, _, cookie = call(p, "/api/admin/login", {"password": "test-pw"})
        self.assertEqual(st, 200); self.assertIn("HttpOnly", cookie)
        cookie = cookie.split(";")[0]
        st, j, _ = call(p, "/api/admin/enroll-code", {"group": "default"}, cookie)
        code = j["enrollment_code"]
        # consent required, code one-time
        self.assertEqual(call(p, "/api/enroll", {"enrollment_code": code})[0], 400)
        st, j, _ = call(p, "/api/enroll", {"enrollment_code": code, "consent": True,
                        "hostname": "PC1", "user": "u", "os": "Windows 11", "ram_gb": 16})
        self.assertEqual(st, 200); did, token = j["device_id"], j["device_token"]
        self.assertEqual(call(p, "/api/enroll", {"enrollment_code": code, "consent": True})[0], 401)
        # token stored hashed only
        self.assertNotIn(token, json.dumps(server.STORE.data))
        # allowlist: shell rejected, inventory queued
        self.assertEqual(call(p, "/api/admin/commands",
            {"device_id": did, "name": "run_powershell", "params": {}}, cookie)[0], 400)
        st, j, _ = call(p, "/api/admin/commands",
            {"device_id": did, "name": "disk_health", "params": {}}, cookie)
        self.assertEqual(st, 200); cmd_id = j["command"]["id"]
        # destructive needs confirm+reason; uninstall defaults dry-run
        self.assertEqual(call(p, "/api/admin/commands",
            {"device_id": did, "name": "uninstall_app",
             "params": {"app_id": "7zip.7zip"}}, cookie)[0], 400)
        st, j, _ = call(p, "/api/admin/commands",
            {"device_id": did, "name": "uninstall_app", "confirm": True,
             "reason": "ticket 1", "params": {"app_id": "7zip.7zip"}}, cookie)
        self.assertEqual(st, 200); self.assertTrue(j["command"]["params"]["dry_run"])
        # agent polls, reports, replay idempotent
        st, j, _ = call(p, "/api/agent/commands", token=token)
        self.assertEqual(len(j["commands"]), 2)
        body = {"command_id": cmd_id, "ok": True, "result": {"disks": []}}
        self.assertEqual(call(p, "/api/agent/results", body, token=token)[0], 200)
        st, j, _ = call(p, "/api/agent/results", body, token=token)
        self.assertTrue(j.get("duplicate"))
        # bad token + revoke
        self.assertEqual(call(p, "/api/agent/commands", token="nope")[0], 401)
        self.assertEqual(call(p, "/api/admin/revoke", {"device_id": did}, cookie)[0], 200)
        self.assertEqual(call(p, "/api/agent/commands", token=token)[0], 401)
        # audit recorded, no secrets
        audit = json.dumps(server.STORE.data["audit"])
        self.assertIn("command_queued", audit); self.assertNotIn(token, audit)

if __name__ == "__main__":
    unittest.main()
