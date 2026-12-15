"""Build Hell Coup (Windows + WebGL) from a git ref in a dedicated worktree, run the QA floors and web_smoke, print PASS/FAIL.

python tools/ci.py [ref, default main] [--floors 7,8,9,...] [--skip win|web|qa|smoke ...] [--out DIR]

Why a separate worktree: Unity's project lock is per folder, so <repo>/.claude/worktrees/ci opens in batch mode
while the Editor keeps the main folder open. Its Library is its own; the first import is slow, later runs reuse it.
Output: <repo>/.claude/ci-out/<date-time>_<sha>/ (git-ignored; copy what you want to keep)  (logs, QA stills, web stills, summary.txt). Nothing is committed or pushed.
Env: UNITY=<Unity.exe> overrides the editor path (default: Unity Hub's 6000.6.7f1).
Needs for web_smoke: pip install playwright && playwright install chromium (missing -> SKIP, not PASS).
"""
import argparse, datetime, os, re, shutil, subprocess, sys, time, winreg

FLOORS = "7,8,9,12,13,14,15,16,17,19,22,23,24"
UNITY = os.environ.get("UNITY", r"C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe")
BAD = re.compile(r"QA melee FAIL|TIMEOUT|Exception|error CS\d+|^Error|\bERROR\b|BUILD missing", re.M)
HERE = os.path.dirname(os.path.abspath(__file__))
PREFS = None  # set from ProjectSettings in main(); the player keeps its window size here; -screen-* flags would overwrite the user's own setting
results = []  # (name, status PASS/FAIL/SKIP, detail)


def sh(cmd, **kw):
    return subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace", **kw)


def scan(log):
    """Lines of a log that look like trouble, with their line numbers."""
    if not os.path.exists(log): return ["(no log written)"]
    with open(log, encoding="utf-8", errors="replace") as f:
        return [f"{log}:{n}: {l.strip()[:200]}" for n, l in enumerate(f, 1) if BAD.search(l)]


def screen_prefs(restore=None):
    """No arg: snapshot the player's Screenmanager registry values. With a snapshot: put them back (values the QA runs added are removed)."""
    try: k = winreg.OpenKey(winreg.HKEY_CURRENT_USER, PREFS, 0, winreg.KEY_ALL_ACCESS)
    except OSError:
        if restore is None: return {}
        k = winreg.CreateKey(winreg.HKEY_CURRENT_USER, PREFS)
    with k:
        cur = {}
        for i in range(winreg.QueryInfoKey(k)[1]):
            n, v, t = winreg.EnumValue(k, i)
            if n.startswith("Screenmanager"): cur[n] = (v, t)
        if restore is None: return cur
        for n in cur:
            if n not in restore: winreg.DeleteValue(k, n)
        for n, (v, t) in restore.items(): winreg.SetValueEx(k, n, 0, t, v)


def unity(ci, log, *args, timeout):
    try:
        p = subprocess.run([UNITY, "-batchmode", "-quit", "-nographics", "-projectPath", ci, *args, "-logFile", log], timeout=timeout)
        return p.returncode
    except subprocess.TimeoutExpired:
        return "timeout"


def build(name, ci, out, method, *extra):
    log = os.path.join(out, f"build_{name}.log")
    t = time.time(); rc = unity(ci, log, *extra, "-executeMethod", method, timeout=7200)
    ok = rc == 0 and "BUILD RESULT Succeeded" in open(log, encoding="utf-8", errors="replace").read() if os.path.exists(log) else False
    bad = scan(log)
    results.append((f"build {name}", "PASS" if ok else "FAIL", f"{time.time() - t:.0f}s rc={rc} {log}" + ("".join("\n    " + b for b in bad[:8]) if not ok else "")))
    return ok


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("ref", nargs="?", default="main")
    ap.add_argument("--floors", default=FLOORS)
    ap.add_argument("--skip", nargs="*", default=[], choices=["win", "web", "qa", "smoke"])
    ap.add_argument("--out")
    a = ap.parse_args()
    if not os.path.exists(UNITY): sys.exit(f"Unity editor not found: {UNITY} (set UNITY=...)")

    # repo root = the main checkout, whichever worktree this script was started from
    common = sh(["git", "-C", HERE, "rev-parse", "--path-format=absolute", "--git-common-dir"]).stdout.strip()
    repo = os.path.dirname(common)
    ci = os.path.join(repo, ".claude", "worktrees", "ci")
    sha = sh(["git", "-C", repo, "rev-parse", "--short", a.ref]).stdout.strip()
    if not sha: sys.exit(f"unknown ref {a.ref}")
    out = os.path.abspath(a.out or os.path.join(repo, ".claude", "ci-out", f"{datetime.datetime.now():%Y%m%d-%H%M}_{sha}"))
    os.makedirs(out, exist_ok=True)

    if os.path.isdir(ci): r = sh(["git", "-C", ci, "checkout", "-f", "--detach", a.ref])  # -f: only ci's own tracked files; Library/Build are ignored
    else: r = sh(["git", "-C", repo, "worktree", "add", "--detach", ci, a.ref])
    if r.returncode: sys.exit("worktree failed: " + r.stderr)
    print(f"ref {a.ref} = {sha}, build checkout {ci}, output {out}", flush=True)

    global PREFS
    ps = open(os.path.join(ci, "ProjectSettings", "ProjectSettings.asset"), encoding="utf-8").read()
    PREFS = "Software\\" + re.search(r"companyName: (.*)", ps)[1].strip() + "\\" + re.search(r"productName: (.*)", ps)[1].strip()
    build_dir = os.path.join(ci, "Build"); web = os.path.join(out, "web")
    find_exe = lambda: next((os.path.join(build_dir, f) for f in (os.listdir(build_dir) if os.path.isdir(build_dir) else []) if f.endswith(".exe") and f != "UnityCrashHandler64.exe"), "")
    if "win" not in a.skip:
        shutil.rmtree(build_dir, ignore_errors=True)  # a stale exe must not pass for a fresh build; the exe name follows the product name
        build("win", ci, out, "BuildTools.BuildWin", "-buildTarget", "Win64")  # explicit: the checkout may still be on WebGL from the last run
    if "web" not in a.skip:
        shutil.rmtree(web, ignore_errors=True)
        build("web", ci, out, "BuildTools.BuildWeb", "-buildTarget", "WebGL", "-webOut", web)

    exe = find_exe()
    if "qa" not in a.skip:
        if not exe: results.append(("qa", "SKIP", "no Windows build"))
        else:
            prefs = screen_prefs()
            for n in a.floors.split(","):
                d = os.path.join(out, f"qa{n}"); os.makedirs(d, exist_ok=True); log = os.path.join(d, "player.log")
                t = time.time()  # sequential: every run shares one PlayerPrefs key
                try: rc = subprocess.run([exe, "-screen-fullscreen", "0", "-screen-width", "960", "-screen-height", "540", "-autoshot", os.path.join(d, "s"), "-qafloor", n, "-logFile", log], timeout=1500).returncode
                except subprocess.TimeoutExpired: rc = "timeout"  # run() kills the child on timeout
                text = open(log, encoding="utf-8", errors="replace").read() if os.path.exists(log) else ""
                bad = scan(log); png = len([f for f in os.listdir(d) if f.endswith(".png")])
                ok = rc == 0 and not bad and png > 0
                results.append((f"qa floor {n}", "PASS" if ok else "FAIL", f"{time.time() - t:.0f}s rc={rc} melee PASS={text.count('QA melee PASS')} stills={png}" + "".join("\n    " + b for b in bad[:10])))

            screen_prefs(prefs)
    if "smoke" not in a.skip:
        if not os.path.exists(os.path.join(web, "index.html")): results.append(("web_smoke", "SKIP", "no WebGL build"))
        elif sh([sys.executable, "-c", "import playwright"]).returncode:
            results.append(("web_smoke", "SKIP", "pip install playwright && playwright install chromium"))
        else:
            p = sh([sys.executable, os.path.join(HERE, "web_smoke.py"), web, os.path.join(out, "web_smoke")])
            bad = scan(os.path.join(out, "web_smoke", "console.log")) + [l for l in re.findall(r"^.*\[(?:error|pageerror)\].*$", open(os.path.join(out, "web_smoke", "console.log"), encoding="utf-8").read(), re.M)][:8] if os.path.exists(os.path.join(out, "web_smoke", "console.log")) else []
            results.append(("web_smoke", "PASS" if p.returncode == 0 else "FAIL", (p.stdout + p.stderr).strip()[-300:] + "".join("\n    " + b for b in bad[:10])))

    lines = [f"{s:4} {n}: {d}" for n, s, d in results]
    ok = bool(results) and all(s == "PASS" for _, s, _ in results)  # a step that could not run (SKIP) is not a pass; leave it out with --skip on purpose
    text = "\n".join(lines) + f"\n{'PASS' if ok else 'FAIL'} - {out}\n"
    open(os.path.join(out, "summary.txt"), "w", encoding="utf-8").write(text); print(text)
    sys.exit(0 if ok else 1)


if __name__ == "__main__":
    main()
