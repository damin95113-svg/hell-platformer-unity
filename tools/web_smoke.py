"""Serve a Hell Coup WebGL build over plain local HTTP, play it in headless Chromium, save review images.

python tools/web_smoke.py <build dir> <out dir> [url query, default "autoshot=web&qafloor=12"] [seconds, default 600]
  - page_NN.png  full page (HUD included) at load and every 10 s
  - web_*.png    the game's own QA stills (offscreen 960x540, no HUD), decoded from "QA png" console lines
  - console.log  every console line except the PNG data; exit code 1 on "QA melee FAIL", a page error or no load
Query "" plays the normal game: title screen, real save key. Needs: pip install playwright && playwright install chromium
"""
import base64, functools, http.server, os, sys, threading, time
from playwright.sync_api import sync_playwright

build, out = sys.argv[1], sys.argv[2]
query = sys.argv[3] if len(sys.argv) > 3 else "autoshot=web&qafloor=12"
seconds = float(sys.argv[4]) if len(sys.argv) > 4 else 600
os.makedirs(out, exist_ok=True)

handler = functools.partial(http.server.SimpleHTTPRequestHandler, directory=build)
handler.func.extensions_map[".wasm"] = "application/wasm"
handler.func.log_message = lambda *a: None
server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), handler)
threading.Thread(target=server.serve_forever, daemon=True).start()
url = f"http://127.0.0.1:{server.server_port}/index.html" + (f"?{query}" if query else "")

failed, last, truncated = False, [time.time()], [0]
log = open(os.path.join(out, "console.log"), "w", encoding="utf-8")

def on_console(msg):
    global failed
    text = msg.text.split("\n")[0]
    if text.startswith("QA png "):
        try:  # msg.text is cut short for a big PNG; the argument keeps the whole string
            _, _, name, data = (msg.args[0].json_value() if msg.args else msg.text).split(" ", 3)
            png = base64.b64decode(data)
            if not png.endswith(b"IEND\xaeB`\x82"): raise ValueError("cut short")
            with open(os.path.join(out, name), "wb") as f: f.write(png)
            text = "QA png " + name
        except Exception as e: truncated[0] += 1; text = f"QA png not saved ({e})"  # shortcut: Unity cuts a long console line (~8 KB), so most stills are lost; fix = chunk the line in Qa.cs
    if "QA melee FAIL" in text or msg.type == "error": failed = True
    if text.startswith("QA"): last[0] = time.time()
    log.write(f"[{msg.type}] {text}\n"); log.flush()

with sync_playwright() as p:
    browser = p.chromium.launch(args=["--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--autoplay-policy=no-user-gesture-required"])
    page = browser.new_page(viewport={"width": 1280, "height": 760})
    page.on("console", on_console)
    page.on("pageerror", lambda e: (log.write(f"[pageerror] {e}\n"), globals().update(failed=True)))
    page.goto(url)
    try:  # the default template hides its loading bar once the game is running
        page.wait_for_function("getComputedStyle(document.querySelector('#unity-loading-container')).display === 'none'", timeout=120000)
    except Exception:
        print("game did not finish loading"); failed = True
    start, n = time.time(), 0
    while time.time() - start < seconds:
        page.screenshot(path=os.path.join(out, f"page_{n:02d}.png")); n += 1
        if query and time.time() - last[0] > 60: break  # quiet longer than a bot fight's tail: it reached Application.Quit
        if not query and n >= 3: break
        page.wait_for_timeout(10000)
    browser.close()
server.shutdown()
print(("FAIL" if failed else "OK") + f" - see {out} ({truncated[0]} QA stills lost to console truncation)")
sys.exit(1 if failed else 0)
