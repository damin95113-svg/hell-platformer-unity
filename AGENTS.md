# Hell Coup

- Work directly in this Unity project. Art job folders hold original sources and outputs for a single asset task.
- Claude Opus owns game and level design, creative or technical decisions, and their implementation. Invoke Claude Code with --model opus for these tasks.
- Codex coordinates, assigns work, checks tooling, runs agreed builds and QA, and delivers results and captures.
- Use Gemini through Google Antigravity CLI and its built-in Nano Banana for new 2D art and raster edits, including UI, props and effects. Use the legacy paid image API route only when the user chooses it.
- Use Claude Code with the Blender MCP for 3D. Save the .blend and any agreed exports in the assigned job folder.
- Use Claude and Sprite Gen to convert supplied character and creature artwork to game-ready pixel sprites. New source designs still route to Nano Banana.
- Use Claude and Pixelcore to build and export background depth planes from the brief or the supplied source art. Keep background motion and sprite pivots consistent with the current Unity project.
- Start with the installed skills relevant to the task. Check the project skill folders and available official documentation when the needed workflow is missing.
- For parallel CLI work use `python tools/art_dispatch.py`. Keep each worker's writes in its own output directory. Codex reviews the output before it enters Assets.
- UI and mood images under `_art/references` are visual references. Use original artwork and respect their attribution. The UI references are on hold until a UI task is requested.

