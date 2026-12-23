"""AIO Agent protocol (Phase 2). Allowlist only; no arbitrary shell."""
import hashlib, hmac, secrets, time

ALLOWED_COMMANDS = {"inventory_now","list_apps","license_status","disk_health",
                    "set_policy","uninstall_app","update_agent","uninstall_agent"}
DESTRUCTIVE = {"uninstall_app","uninstall_agent"}
POLICY_SCHEMA = {  # key -> (type, min, max)
    "block_install": (bool, None, None),
    "collect_license": (bool, None, None),
    "collect_disk_health": (bool, None, None),
    "inventory_interval_min": (int, 5, 1440),
}
APP_ID_RE = __import__("re").compile(r"^[A-Za-z0-9][A-Za-z0-9._-]{1,80}$")

def hash_token(token): return hashlib.sha256(token.encode()).hexdigest()
def new_token(): return secrets.token_urlsafe(32)
def verify_token(token, stored_hash): return hmac.compare_digest(hash_token(token), stored_hash)

def validate_command(cmd, now=None):
    now = time.time() if now is None else now
    if not isinstance(cmd, dict): return "command must be an object"
    name = cmd.get("name")
    if name not in ALLOWED_COMMANDS: return f"command not allowlisted: {name!r}"
    if not cmd.get("id") or not cmd.get("nonce"): return "id and nonce required"
    if float(cmd.get("expires_at", 0)) <= now: return "command expired"
    params = cmd.get("params") or {}
    if name == "set_policy":
        err = validate_policy(params.get("policy"))
        if err: return err
    if name == "uninstall_app":
        if not APP_ID_RE.match(str(params.get("app_id",""))): return "valid catalog app_id required"
        if params.get("dry_run") is not True: return "Phase 2: uninstall_app is dry-run only (real uninstall = Phase 3)"
    if name in DESTRUCTIVE and not str(cmd.get("reason","")).strip():
        return "destructive command requires admin reason"
    if name == "update_agent" and not __import__("re").fullmatch(r"[0-9a-fA-F]{64}", str(params.get("sha256",""))):
        return "update_agent requires signed package sha256 (64 hex)"
    return None

def validate_policy(policy):
    if not isinstance(policy, dict) or not policy: return "policy object required"
    for k, v in policy.items():
        if k not in POLICY_SCHEMA: return f"policy key not allowlisted: {k}"
        typ, lo, hi = POLICY_SCHEMA[k]
        if typ is bool and not isinstance(v, bool): return f"{k} must be bool"
        if typ is int and (not isinstance(v, int) or isinstance(v, bool) or not lo <= v <= hi):
            return f"{k} must be int {lo}-{hi}"
    return None

def disk_health_row(d):
    """Normalize one drive; honest N/A, never guessed. HDD wear = N/A."""
    media = str(d.get("media","")).upper()
    wear = d.get("wear_used_percent")
    if media == "HDD": wear_out = "N/A (not applicable to HDD)"
    elif wear is None: wear_out = "N/A (not exposed by bus/bridge)"
    else: wear_out = f"{wear}%"
    hours = d.get("power_on_hours")
    return {"model": d.get("model","N/A"), "bus": d.get("bus","N/A"), "media": media or "N/A",
            "power_on_hours": hours if hours is not None else "N/A (not exposed by bus/bridge)",
            "power_cycles": d.get("power_cycles", "N/A"), "wear_used": wear_out,
            "temperature_c": d.get("temperature_c", "N/A"),
            "available_spare_percent": d.get("available_spare_percent", "N/A"),
            "media_errors": d.get("media_errors", "N/A"), "source": d.get("source","N/A")}
