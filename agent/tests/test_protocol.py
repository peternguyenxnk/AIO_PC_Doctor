import sys, time, unittest
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from protocol import validate_command, validate_policy, hash_token, verify_token, disk_health_row

def cmd(name, **kw):
    c = {"id":"1","nonce":"n","name":name,"expires_at":time.time()+60,"params":{}}
    c.update(kw); return c

class T(unittest.TestCase):
    def test_allowlist(self):
        self.assertIsNone(validate_command(cmd("inventory_now")))
        self.assertIsNotNone(validate_command(cmd("run_powershell")))
        self.assertIsNotNone(validate_command(cmd("inventory_now", expires_at=1)))
    def test_uninstall_dry_run_only(self):
        self.assertIsNone(validate_command(cmd("uninstall_app", reason="ticket 1",
            params={"app_id":"7zip.7zip","dry_run":True})))
        self.assertIsNotNone(validate_command(cmd("uninstall_app", reason="x",
            params={"app_id":"7zip.7zip","dry_run":False})))
        self.assertIsNotNone(validate_command(cmd("uninstall_app",
            params={"app_id":"a; rm -rf","dry_run":True})))
    def test_policy(self):
        self.assertIsNone(validate_policy({"block_install":True,"inventory_interval_min":60}))
        self.assertIsNotNone(validate_policy({"run_script":"x"}))
        self.assertIsNotNone(validate_policy({"inventory_interval_min":1}))
    def test_token_hash(self):
        self.assertTrue(verify_token("abc", hash_token("abc")))
        self.assertFalse(verify_token("abd", hash_token("abc")))
    def test_disk_na(self):
        r = disk_health_row({"model":"HDD1","media":"HDD","power_on_hours":12345})
        self.assertEqual(r["power_on_hours"], 12345); self.assertIn("N/A", r["wear_used"])
        r = disk_health_row({"model":"SSD1","media":"SSD","wear_used_percent":42})
        self.assertEqual(r["wear_used"], "42%"); self.assertIn("N/A", str(r["power_on_hours"]))
if __name__ == "__main__": unittest.main()
