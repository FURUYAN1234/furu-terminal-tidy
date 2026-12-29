"""Verify the exact extracted file set, including docs and source."""
from pathlib import Path
import hashlib, json, sys
root = Path(__file__).resolve().parents[1]
manifest = root / "SHA256SUMS.json"
files = sorted(p for p in root.rglob("*") if ".git" not in p.relative_to(root).parts)
if any(p.is_symlink() for p in files):
    sys.exit("Unexpected symbolic link")
actual = {p.relative_to(root).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
          for p in files if p.is_file() and p != manifest}
expected = json.loads(manifest.read_text(encoding="utf-8"))
bad = [p for p in sorted(actual.keys() | expected.keys()) if actual.get(p) != expected.get(p)]
if bad or not expected:
    sys.exit("Unexpected, changed or missing files: " + repr(bad))
print("Verified", len(actual), "files")
