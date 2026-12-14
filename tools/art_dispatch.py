import argparse
import concurrent.futures
import json
import os
from pathlib import Path
import re
import shutil
import socket
import subprocess
import sys
from datetime import datetime, timezone

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "_art"
SKILLS = ROOT / ".claude" / "skills"
MCP = ROOT / ".mcp.json"
USER = Path.home()
AGY = USER / "AppData/Local/agy/bin/agy.exe"
GEMINI = USER / "AppData/Roaming/npm/node_modules/@google/gemini-cli/bundle/gemini.js"
EXTENSION = USER / ".gemini/extensions/nanobanana/gemini-extension.json"
ROLES = {
    "2d": "Use only Nano Banana to originate or edit bitmap game art. Deliver the requested PNG files.",
    "3d": "Use the Blender MCP to model and render. Save an owned .blend and any requested renders.",
    "sprite": "Use the Sprite Gen skill for pixel conversion or sprite cleanup of supplied designs. Preserve facing, pivots and frame dimensions.",
    "background": "Use the Pixelcore skill to build and export the background. Deliver independent depth planes and editable scene sources.",
}


def blender_available():
    try:
        with socket.create_connection(("127.0.0.1", 9876), timeout=0.6):
            return True
    except OSError:
        return False


def agy_authenticated():
    if not AGY.is_file():
        return False
    try:
        check = subprocess.run([str(AGY), "login", "--status"], stdout=subprocess.DEVNULL,
                               stderr=subprocess.DEVNULL, timeout=8)
        return check.returncode == 0
    except (OSError, subprocess.TimeoutExpired):
        return False


def doctor():
    return {
        "antigravity_cli": AGY.is_file(),
        "antigravity_google_login": agy_authenticated(),
        "claude_cli": bool(shutil.which("claude")),
        "gemini_cli": bool(shutil.which("node") and GEMINI.is_file()),
        "nanobanana_extension": EXTENSION.is_file(),
        "image_api_key_in_environment": bool(os.getenv("NANOBANANA_API_KEY") or os.getenv("GEMINI_API_KEY")),
        "blender_mcp_registered": MCP.is_file() and "blender" in json.loads(MCP.read_text(encoding="utf-8-sig"))["mcpServers"],
        "blender_loopback_ready": blender_available(),
        "sprite_gen_skill": (SKILLS / "sprite-gen/SKILL.md").is_file(),
        "pixelcore_skill": (SKILLS / "pixelcore/SKILL.md").is_file(),
    }


def prompt_for(job, outputs):
    role = job["role"]
    skill = {"sprite": "sprite-gen", "background": "pixelcore"}.get(role)
    lines = [
        "You are a Hell Coup production worker. Codex integrates, reviews and builds.",
        f"Task: {job['brief']}",
        ROLES[role],
        f"Write deliverables only inside {outputs}. Use the supplied references only for inspiration.",
        "Use original designs. Leave Unity project code, runtime art, and other workers' files alone.",
        "Return the files produced and any verification that could not be completed. Report a missing tool rather than changing providers.",
    ]
    if skill:
        lines.append(f"Read and use this skill first: {SKILLS / skill / 'SKILL.md'}")
    for item in job.get("inputs", []):
        path = (ROOT / item).resolve()
        if not path.is_relative_to(ROOT) or not path.exists():
            raise ValueError(f"Missing or out-of-project input: {item}")
        lines.append(f"Reference input: {path}")
    return "\n".join(lines)


def dispatch(job, batch, readiness, allow_image_api):
    role = job["role"]
    directory = batch / job["id"]
    directory.mkdir()
    (directory / "brief.txt").write_text(prompt_for(job, directory), encoding="utf-8")

    input_file = directory / "brief.txt"
    use_legacy_api = role == "2d" and allow_image_api
    if role == "2d" and not use_legacy_api:
        missing = [key for key in ("antigravity_cli", "antigravity_google_login") if not readiness[key]]
        brief = input_file.read_text(encoding="utf-8")
        command = [str(AGY), "--mode", "accept-edits", "--output-format", "json", "--print",
                   brief + "\nCall the built-in Nano Banana image generation tool and put the resulting images inside the job directory."]
    elif use_legacy_api:
        required = ("gemini_cli", "nanobanana_extension", "image_api_key_in_environment")
        missing = [key for key in required if not readiness[key]]
        command = [
            shutil.which("node"), str(GEMINI), "-e", "nanobanana", "--approval-mode", "default",
            "--allowed-mcp-server-names", "nanobanana",
            "--allowed-tools", "mcp__nanobanana__generate_image", "mcp__nanobanana__edit_image",
            "-o", "json", "-p", "Generate the requested asset with Nano Banana now.",
        ]
    else:
        requirements = {
            "3d": ("blender_mcp_registered", "blender_loopback_ready"),
            "sprite": ("sprite_gen_skill",),
            "background": ("pixelcore_skill",),
        }
        missing = [key for key in ("claude_cli", *requirements[role]) if not readiness[key]]
        command = [shutil.which("claude"), "-p", "--model", "opus", "--permission-mode", "acceptEdits", "--output-format", "json"]
        if role == "3d":
            command += ["--strict-mcp-config", "--mcp-config", str(MCP), "--allowedTools", "mcp__blender__*"]

    if missing:
        result = {"id": job["id"], "role": role, "status": "blocked", "requires": missing}
    else:
        env = os.environ.copy()
        env["PYTHONUTF8"] = "1"
        chrome = Path(r"C:\Program Files\Google\Chrome\Application\chrome.exe")
        if role == "background" and chrome.is_file():
            env.setdefault("CHROME", str(chrome))
            env.setdefault("PX_GPU", "gl")
        if use_legacy_api:
            env.setdefault("GEMINI_API_KEY", env.get("NANOBANANA_API_KEY", ""))
            env.setdefault("NANOBANANA_API_KEY", env.get("GEMINI_API_KEY", ""))
            env["NANOBANANA_OUTPUT_DIR"] = str(directory)
        if role == "sprite":
            venv = SKILLS / "sprite-gen/.venv/Scripts"
            env["PATH"] = str(venv) + os.pathsep + env.get("PATH", "")
        try:
            with input_file.open("rb") as stdin, (directory / "worker.json").open("wb") as stdout, (directory / "worker.err").open("wb") as stderr:
                prompt_input = stdin if role != "2d" or use_legacy_api else subprocess.DEVNULL
                completed = subprocess.run(command, stdin=prompt_input, stdout=stdout, stderr=stderr,
                                           cwd=directory, env=env, timeout=720)
            assets = [str(path.relative_to(directory)) for path in directory.rglob("*")
                      if path.suffix.lower() in {".png", ".jpg", ".webp", ".blend", ".aseprite", ".glb", ".js", ".html"}]
            result = {"id": job["id"], "role": role,
                      "status": "review" if completed.returncode == 0 and assets else "incomplete",
                      "exit_code": completed.returncode, "assets": sorted(assets)}
        except (OSError, subprocess.TimeoutExpired) as exc:
            result = {"id": job["id"], "role": role, "status": "incomplete", "detail": type(exc).__name__}
    (directory / "status.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    return result


def read_jobs(path):
    jobs = json.loads(path.read_text(encoding="utf-8-sig"))
    if not isinstance(jobs, list) or not jobs:
        raise ValueError("Expected a non-empty JSON array of jobs.")
    used = set()
    for job in jobs:
        name = job["id"]
        if not re.fullmatch(r"[a-z0-9][a-z0-9-]{0,45}", name) or name in used:
            raise ValueError(f"Invalid or duplicate job id: {name}")
        if job["role"] not in ROLES or not job["brief"].strip():
            raise ValueError(f"Unknown role or empty brief: {name}")
        used.add(name)
        prompt_for(job, ART)
    return jobs


def main():
    parser = argparse.ArgumentParser(description="Dispatch Hell Coup art jobs in parallel.")
    sub = parser.add_subparsers(dest="operation", required=True)
    sub.add_parser("doctor")
    plan = sub.add_parser("plan")
    plan.add_argument("manifest", type=Path)
    run = sub.add_parser("run")
    run.add_argument("manifest", type=Path)
    run.add_argument("--workers", type=int, choices=(1, 2, 3), default=2)
    run.add_argument("--allow-image-api", action="store_true")
    options = parser.parse_args()
    if options.operation == "doctor":
        print(json.dumps(doctor(), ensure_ascii=False, indent=2))
        return 0
    jobs = read_jobs(options.manifest)
    if options.operation == "plan":
        for job in jobs:
            print(job["id"], job["role"])
        return 0
    batch = ART / "dispatch" / datetime.now(timezone.utc).strftime("%Y%m%d-%H%M%S-%f")
    batch.mkdir(parents=True)
    readiness = doctor()
    with concurrent.futures.ThreadPoolExecutor(max_workers=options.workers) as executor:
        tasks = [executor.submit(dispatch, job, batch, readiness, options.allow_image_api) for job in jobs]
        results = [task.result() for task in tasks]
    print(json.dumps({"batch": str(batch), "jobs": results}, ensure_ascii=False, indent=2))
    return 0 if all(result["status"] == "review" for result in results) else 2


if __name__ == "__main__":
    sys.exit(main())

