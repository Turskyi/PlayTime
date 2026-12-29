# Agent Guidelines

- **Do it yourself:** Do not ask the user to perform steps you can safely
  execute yourself (for example: running builds, regenerating Unity scenes in
  batch mode, running tests or verification scripts, or restarting an app to
  release a lock when safe to do so). Only hand off steps that genuinely require
  human input, credentials, hardware, or interactive playtesting/judgment.
- **Preserve baseline scenes:** Keep `Start Screen`, `Level 1`, `Level 2`, and
  `End Screen` untouched unless the user explicitly asks to modify them.
- **Unity scene safety:** When rebuilding scenes via C# Editor scripts in batch
  mode, close Unity cleanly (never force-kill unless hung), confirm
  `Temp/UnityLockfile` is gone, inspect the batch log for errors, and reopen the
  project if the user was working in it.

# This file should never exceed 200 lines of code, meaning, this line should never be below line number 200. If we need to add something to this file, we simply have to remove something less critical.