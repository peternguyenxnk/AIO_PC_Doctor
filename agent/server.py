"""AIO Agent Phase 2 admin server prototype (stdlib only).

Security model (docs/AGENT_REMOTE_PLAN.md): consent-first enrollment with a
one-time 15-minute code, per-device token stored only as SHA-256 hash,
revocable devices, admin login with HttpOnly session cookie, allowlisted
commands only (never arbitrary shell), expiry/nonce/replay checks, audit log.
Binds 127.0.0.1 by default; use --cert/--key for HTTPS on LAN/VPN.
Admin password: set AIO_ADMIN_PASSWORD_HASH to sha256 hex of the password.
"""
import argparse, hashlib, hmac, json, os, secrets, ssl, threading, time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from protocol import validate_command, hash_token, new_token, ALLOWED_COMMANDS, DESTRUCTIVE

ENROLL_TTL = 15 * 60
CMD_TTL = 10 * 60
SESSION_TTL = 8 * 3600

class Store:
    def __init__(self, path=None):
        self.path = Path(path) if path else None
        self.lock = threading.Lock()
        self.data = {"enrollments": {}, "devices": {}, "commands": {}, "audit": []}
        if self.path and self.path.exists():
            self.data.update(json.loads(self.path.read_text(encoding="utf-8")))
    def save(self):
        if self.path:
            tmp = self.path.with_suffix(".tmp")
            tmp.write_text(json.dumps(self.data, indent=1), encoding="utf-8")
            tmp.replace(self.path)
    def audit(self, actor, action, detail):
        self.data["audit"].append({"ts": time.time(), "actor": actor,
                                   "action": action, "detail": detail})
        self.data["audit"] = self.data["audit"][-1000:]

STORE = Store(os.environ.get("AIO_AGENT_STORE"))
SESSIONS = {}

def admin_ok(handler):
    cookie = handler.headers.get("Cookie", "")
    for part in cookie.split(";"):
        k, _, v = part.strip().partition("=")
        if k == "aio_session" and v in SESSIONS and SESSIONS[v] > time.time():
            return True
    return False

def device_from(handler):
    auth = handler.headers.get("Authorization", "")
    if not auth.startswith("Bearer "):
        return None, None
    digest = hash_token(auth[7:].strip())
    for did, dev in STORE.data["devices"].items():
        if not dev.get("revoked") and hmac.compare_digest(digest, dev["token_hash"]):
            return did, dev
    return None, None

class Handler(BaseHTTPRequestHandler):
    def log_message(self, *a):  # no token leakage into logs
        pass
    def send_json(self, code, obj, extra=None):
        body = json.dumps(obj).encode()
        self.send_response(code)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        for k, v in (extra or {}).items():
            self.send_header(k, v)
        self.end_headers(); self.wfile.write(body)
    def read_json(self):
        n = int(self.headers.get("Content-Length") or 0)
        if n > 1_000_000:
            raise ValueError("body too large")
        return json.loads(self.rfile.read(n) or b"{}")
    def do_GET(self):
        if self.path in ("/", "/admin"):
            body = ADMIN_HTML.encode()
            self.send_response(200)
            self.send_header("Content-Type", "text/html; charset=utf-8")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers(); self.wfile.write(body); return
        if self.path == "/api/admin/state":
            if not admin_ok(self): return self.send_json(401, {"error": "login required"})
            with STORE.lock:
                devs = [{k: v for k, v in d.items() if k != "token_hash"}
                        for d in STORE.data["devices"].values()]
                cmds = list(STORE.data["commands"].values())[-100:]
                audit = STORE.data["audit"][-100:]
            return self.send_json(200, {"devices": devs, "commands": cmds, "audit": audit,
                                        "allowed_commands": sorted(ALLOWED_COMMANDS)})
        if self.path == "/api/agent/commands":
            did, dev = device_from(self)
            if not did: return self.send_json(401, {"error": "bad/revoked device token"})
            now = time.time(); out = []
            with STORE.lock:
                dev["last_seen"] = now
                for c in STORE.data["commands"].values():
                    if c["device_id"] == did and c["status"] == "pending":
                        if c["expires_at"] <= now:
                            c["status"] = "expired"
                        else:
                            c["status"] = "claimed"; out.append(c)
                STORE.save()
            return self.send_json(200, {"commands": out})
        self.send_json(404, {"error": "not found"})
    def do_POST(self):
        try:
            body = self.read_json()
        except Exception as e:
            return self.send_json(400, {"error": str(e)})
        routes = {"/api/admin/login": self.login, "/api/admin/enroll-code": self.enroll_code,
                  "/api/admin/commands": self.queue_command, "/api/admin/revoke": self.revoke,
                  "/api/enroll": self.enroll, "/api/agent/heartbeat": self.heartbeat,
                  "/api/agent/results": self.results}
        fn = routes.get(self.path)
        if not fn: return self.send_json(404, {"error": "not found"})
        fn(body)
    def login(self, body):
        expected = os.environ.get("AIO_ADMIN_PASSWORD_HASH", "")
        given = hashlib.sha256(str(body.get("password", "")).encode()).hexdigest()
        if not expected or not hmac.compare_digest(given, expected):
            return self.send_json(401, {"error": "bad password (set AIO_ADMIN_PASSWORD_HASH)"})
        sid = secrets.token_urlsafe(32); SESSIONS[sid] = time.time() + SESSION_TTL
        cookie = f"aio_session={sid}; HttpOnly; SameSite=Strict; Path=/; Max-Age={SESSION_TTL}"
        self.send_json(200, {"ok": True}, {"Set-Cookie": cookie})
    def enroll_code(self, body):
        if not admin_ok(self): return self.send_json(401, {"error": "login required"})
        code = secrets.token_urlsafe(18)
        with STORE.lock:
            STORE.data["enrollments"][hash_token(code)] = {
                "expires_at": time.time() + ENROLL_TTL,
                "group": str(body.get("group", "default"))[:64], "used": False}
            STORE.audit("admin", "enroll_code_created", body.get("group", "default")); STORE.save()
        self.send_json(200, {"enrollment_code": code, "expires_in_min": 15})
    def enroll(self, body):
        digest = hash_token(str(body.get("enrollment_code", "")))
        with STORE.lock:
            enr = STORE.data["enrollments"].get(digest)
            if not enr or enr["used"] or enr["expires_at"] <= time.time():
                return self.send_json(401, {"error": "enrollment code invalid/expired/used"})
            if body.get("consent") is not True:
                return self.send_json(400, {"error": "explicit user consent required"})
            enr["used"] = True
            did = secrets.token_hex(8); token = new_token()
            STORE.data["devices"][did] = {
                "id": did, "token_hash": hash_token(token), "group": enr["group"],
                "hostname": str(body.get("hostname", ""))[:128],
                "user": str(body.get("user", ""))[:128],
                "os": str(body.get("os", ""))[:128], "ram_gb": body.get("ram_gb"),
                "agent_version": str(body.get("agent_version", ""))[:32],
                "enrolled_at": time.time(), "last_seen": time.time(),
                "revoked": False, "inventory": {}, "policy": {}}
            STORE.audit("agent", "enrolled", did); STORE.save()
        self.send_json(200, {"device_id": did, "device_token": token})
    def heartbeat(self, body):
        did, dev = device_from(self)
        if not did: return self.send_json(401, {"error": "bad/revoked device token"})
        with STORE.lock:
            dev["last_seen"] = time.time()
            if isinstance(body.get("inventory"), dict):
                dev["inventory"] = body["inventory"]
            STORE.save()
        self.send_json(200, {"ok": True, "policy": dev.get("policy", {})})
    def queue_command(self, body):
        if not admin_ok(self): return self.send_json(401, {"error": "login required"})
        did = str(body.get("device_id", ""))
        with STORE.lock:
            dev = STORE.data["devices"].get(did)
            if not dev or dev.get("revoked"):
                return self.send_json(404, {"error": "device not found/revoked"})
            name = body.get("name"); params = body.get("params") or {}
            if name == "uninstall_app":
                params = dict(params); params.setdefault("dry_run", True)
            cmd = {"id": secrets.token_hex(8), "nonce": secrets.token_hex(8),
                   "device_id": did, "name": name, "params": params,
                   "reason": str(body.get("reason", ""))[:500],
                   "expires_at": time.time() + CMD_TTL, "status": "pending",
                   "queued_at": time.time(), "result": None}
            err = validate_command(cmd)
            if err: return self.send_json(400, {"error": err})
            if name in DESTRUCTIVE and body.get("confirm") is not True:
                return self.send_json(400, {"error": "destructive command requires confirm=true + reason"})
            STORE.data["commands"][cmd["id"]] = cmd
            STORE.audit("admin", "command_queued", f"{did} {name}"); STORE.save()
        self.send_json(200, {"command": cmd})
    def results(self, body):
        did, dev = device_from(self)
        if not did: return self.send_json(401, {"error": "bad/revoked device token"})
        with STORE.lock:
            cmd = STORE.data["commands"].get(str(body.get("command_id", "")))
            if not cmd or cmd["device_id"] != did:
                return self.send_json(404, {"error": "command not found for device"})
            if cmd["status"] in ("done", "failed"):  # idempotent replay
                return self.send_json(200, {"ok": True, "duplicate": True})
            cmd["status"] = "done" if body.get("ok") else "failed"
            cmd["result"] = body.get("result"); cmd["finished_at"] = time.time()
            if cmd["name"] == "set_policy" and body.get("ok"):
                dev["policy"] = cmd["params"].get("policy", {})
            if isinstance(body.get("inventory"), dict):
                dev["inventory"] = body["inventory"]
            STORE.audit(did, "command_result", f"{cmd['name']} {cmd['status']}"); STORE.save()
        self.send_json(200, {"ok": True})
    def revoke(self, body):
        if not admin_ok(self): return self.send_json(401, {"error": "login required"})
        with STORE.lock:
            dev = STORE.data["devices"].get(str(body.get("device_id", "")))
            if not dev: return self.send_json(404, {"error": "device not found"})
            dev["revoked"] = True
            STORE.audit("admin", "device_revoked", dev["id"]); STORE.save()
        self.send_json(200, {"ok": True})

ADMIN_HTML = """<!doctype html><html lang="vi"><head><meta charset="utf-8">
<title>AIO Agent — Quản trị giám sát / Admin</title>
<style>body{font-family:Segoe UI,Arial,sans-serif;margin:24px;background:#f4f6f9;color:#16233a}
.card{background:#fff;border-radius:12px;padding:16px;margin:12px 0;box-shadow:0 1px 4px #0002}
button{background:#1463d8;color:#fff;border:0;border-radius:8px;padding:8px 14px;cursor:pointer}
input,select{padding:8px;border:1px solid #cbd5e1;border-radius:8px}table{width:100%;border-collapse:collapse}
td,th{padding:8px;border-bottom:1px solid #e5eaf2;text-align:left}.tabs button{background:#e8eef7;color:#16233a}
.tabs button.on{background:#1463d8;color:#fff}pre{white-space:pre-wrap;font-size:12px}</style></head>
<body><h2>AIO Agent — Quản trị giám sát <small>(LAN/VPN only · allowlist commands · no shell)</small></h2>
<div class="card" id="login"><input type="password" id="pw" placeholder="Admin password">
<button onclick="login()">Đăng nhập / Login</button> <span id="msg"></span></div>
<div class="card"><button onclick="enrollCode()">Tạo mã enrollment (15 phút)</button>
<button onclick="load()">Tải lại / Reload</button> <code id="code"></code></div>
<div class="card"><h3>Máy / Machines</h3><table id="devs"></table></div>
<div class="card"><div class="tabs" id="tabs"></div><div id="tab"></div></div>
<div class="card"><h3>Gửi lệnh / Send command (allowlist)</h3>
<select id="cmd"></select> <input id="params" size="42" value="{}" title="params JSON">
<input id="reason" placeholder="Lý do / reason (bắt buộc nếu phá hủy)">
<label><input type="checkbox" id="confirm"> Xác nhận / Confirm</label>
<button onclick="sendCmd()">Gửi / Send</button></div>
<div class="card"><h3>Lịch sử lệnh & nhật ký / History & audit</h3><pre id="hist"></pre></div>
<script>
let S=null,sel=null,tab='overview';
const TABS=[['overview','Tổng quan & phần cứng'],['software','Phần mềm'],['license','License'],
['disk','Đĩa HDD/SSD'],['policy','Policy'],['log','Nhật ký']];
async function api(p,m,b){let r=await fetch(p,{method:m||'GET',headers:{'Content-Type':'application/json'},
body:b?JSON.stringify(b):undefined});let j=await r.json();if(!r.ok)throw j.error||r.status;return j}
async function login(){try{await api('/api/admin/login','POST',{password:pw.value});msg.textContent='OK';load()}
catch(e){msg.textContent=e}}
async function enrollCode(){try{let j=await api('/api/admin/enroll-code','POST',{group:'default'});
code.textContent=j.enrollment_code+' (15 min, one-time)'}catch(e){code.textContent=e}}
async function load(){try{S=await api('/api/admin/state')}catch(e){msg.textContent=e;return}
cmd.innerHTML=S.allowed_commands.map(c=>'<option>'+c+'</option>').join('');
devs.innerHTML='<tr><th>Trạng thái</th><th>Máy</th><th>Người dùng</th><th>HĐH</th><th>RAM</th><th>Agent</th><th>Lần cuối</th><th></th></tr>'+
S.devices.map(d=>'<tr><td>'+(d.revoked?'Revoked':(Date.now()/1000-d.last_seen<180?'Online':'Offline'))+'</td><td><b>'+
d.hostname+'</b><br>'+d.id+'</td><td>'+d.user+'</td><td>'+d.os+'</td><td>'+(d.ram_gb??'')+'</td><td>'+d.agent_version+
'</td><td>'+new Date(d.last_seen*1000).toLocaleString()+'</td><td><button onclick="pick(\\''+d.id+'\\')">Chọn</button> '+
'<button onclick="revoke(\\''+d.id+'\\')">Thu hồi</button></td></tr>').join('');
hist.textContent=JSON.stringify({commands:S.commands.slice(-20),audit:S.audit.slice(-20)},null,1);renderTab()}
function pick(id){sel=id;renderTab()}
async function revoke(id){if(confirm('Revoke device token?')){await api('/api/admin/revoke','POST',{device_id:id});load()}}
function renderTab(){tabs.innerHTML=TABS.map(t=>'<button class="'+(tab==t[0]?'on':'')+
'" onclick="tab=\\''+t[0]+'\\';renderTab()">'+t[1]+'</button>').join(' ');
let d=(S?.devices||[]).find(x=>x.id==sel);if(!d){tabEl('Chọn một máy / Select a machine');return}
let inv=d.inventory||{};
let v={overview:inv,software:inv.apps||'Chưa có / none yet — gửi list_apps',
license:inv.license||'Chưa có / none yet — gửi license_status',
disk:inv.disks||'Chưa có / none yet — gửi disk_health',policy:d.policy,log:S.audit.slice(-30)}[tab];
tabEl('<pre>'+JSON.stringify(v,null,1)+'</pre>')}
function tabEl(h){document.getElementById('tab').innerHTML=h}
async function sendCmd(){if(!sel)return alert('Chọn máy trước');
try{await api('/api/admin/commands','POST',{device_id:sel,name:cmd.value,
params:JSON.parse(params.value||'{}'),reason:reason.value,confirm:confirm.checked});load()}catch(e){alert(e)}}
load();
</script></body></html>"""

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--host", default="127.0.0.1")
    ap.add_argument("--port", type=int, default=8443)
    ap.add_argument("--cert"); ap.add_argument("--key")
    a = ap.parse_args()
    if not os.environ.get("AIO_ADMIN_PASSWORD_HASH"):
        raise SystemExit("Set AIO_ADMIN_PASSWORD_HASH (sha256 hex) first.")
    srv = ThreadingHTTPServer((a.host, a.port), Handler)
    if a.cert and a.key:
        ctx = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
        ctx.load_cert_chain(a.cert, a.key); srv.socket = ctx.wrap_socket(srv.socket, server_side=True)
    elif a.host not in ("127.0.0.1", "localhost"):
        raise SystemExit("Refusing plain HTTP on non-localhost: pass --cert/--key (HTTPS LAN/VPN).")
    print(f"AIO Agent admin on {a.host}:{a.port}")
    srv.serve_forever()

if __name__ == "__main__":
    main()
