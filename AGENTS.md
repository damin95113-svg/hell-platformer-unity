# Hell Coup

- Work directly in this Unity project. Art job folders hold original sources and outputs for a single asset task.
- Claude Opus owns game and level design, creative or technical decisions, and their implementation. Invoke Claude Code with --model opus for these tasks.
- Codex coordinates, assigns work, checks tooling, runs agreed builds and QA, and delivers results and captures.
- Use Gemini's Nano Banana for new 2D art and raster edits, including UI, props and effects. Use the legacy paid image API route only when the user chooses it.
- Gemini requests are prompt-only. The user pastes each prompt into Gemini, then saves the result into `_art/inbox/`. Each prompt must stand alone: no file paths, no save instructions, no attached or local reference images, and every rule spelled out in words. One exception: a layout guide image Claude draws (saved as `_art/GEMINI_*_layout.png`) may be attached by the user by hand, for atlases that are cut by position. For consistency across a batch, the later prompts say "same style as the previous image in this chat". Put the paste-ready prompts in `_art/GEMINI_*.md`. Under each prompt give the file name and folder in Korean, for the user.
- Use Claude Code with the Blender MCP for 3D. Save the .blend and any agreed exports in the assigned job folder.
- Use Claude and Sprite Gen to convert supplied character and creature artwork to game-ready pixel sprites. New source designs still route to Nano Banana.
- Use Claude and Pixelcore to build and export background depth planes from the brief or the supplied source art. Keep background motion and sprite pivots consistent with the current Unity project.
- Start with the installed skills relevant to the task. Check the project skill folders and available official documentation when the needed workflow is missing.
- For parallel CLI work use `python tools/art_dispatch.py`. Keep each worker's writes in its own output directory. Codex reviews the output before it enters Assets.
- UI and mood images under `_art/references` are visual references. Use original artwork and respect their attribution. The UI references are on hold until a UI task is requested.

