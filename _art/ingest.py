"""One command after Gemini fills _art/inbox (see _art/GEMINI_TASK.md).
UI pieces inbox/ui_atlas.png (cut into ui_*.png by ui_kit/slice_ui_atlas.py) or inbox/ui_*.png -> _art/ui_kit/ui_fit.py (grid snap + 9-slice rules) -> Assets/Resources/Art/ui_*.png
creature sheets -> _art/minions_new -> wire.py -> Assets/Resources/Art/<kind>_move/_atk.png
Whatever is missing is skipped and named.

usage: .claude/skills/sprite-gen/.venv/Scripts/python.exe _art/ingest.py
"""
import shutil, subprocess, sys
from pathlib import Path

ART = Path(__file__).resolve().parent
ROOT = ART.parent
PY = ROOT / ".claude/skills/sprite-gen/.venv/Scripts/python.exe"
INBOX, MIN = ART / "inbox", ART / "minions_new"
KINDS = {"ram": "green", "ghoul": "green", "spitter": "magenta", "cultist": "green", "behemoth": "green"}


def run(*cmd):
    r = subprocess.run([str(c) for c in cmd], capture_output=True, text=True)
    if r.stdout.strip(): print(r.stdout.strip()[-1500:])
    if r.returncode:
        print("  ! " + " ".join(map(str, cmd[:3])) + " failed:\n" + (r.stderr or r.stdout)[-600:])
    return r.returncode == 0


if (INBOX / "ui_atlas.png").exists():  # (system python: needs scipy, the venv has none) one Gemini atlas -> ui_<name>.png pieces, then the same ui_fit path
    run("python", ART / "ui_kit/slice_ui_atlas.py", "cut", INBOX / "ui_atlas.png")
if any(INBOX.glob("ui_*.png")):
    run(PY, ART / "ui_kit/ui_fit.py")  # prints what went in; pieces Gemini did not deliver keep the hand-drawn kit
kinds = [k for k in KINDS if (INBOX / f"{k}_sheet.png").exists()]
for k in kinds:
    shutil.copy(INBOX / f"{k}_sheet.png", MIN / f"{k}_sheet.png")
wired = kinds and run(PY, MIN / "wire.py", *kinds)

print("creatures in game:", ", ".join(kinds) if wired else "none", "| missing:", ", ".join(k for k in KINDS if k not in kinds) or "none")
sys.exit(0 if kinds or any(INBOX.glob("ui_*.png")) else 1)
