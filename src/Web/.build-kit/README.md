# UI build kit

Builds the screens of the board as a Blazor Web App. The [README in the root](../../../README.md#the-ui-build-kit) explains how it works together with the
backend kit. This file is about running it.

## Before you start

```powershell
npm install --prefix src/Web/.build-kit
```

- It uses the connection in `.eventmodelers/config.json` in the repository root, so you don't connect the board again.
- Turn on handover, or the backend kit sets slices to `Done` instead of `Waiting` and nothing arrives here.
- It builds on `main`, so the backend slice has to be merged first. The run loop of the backend kit does that.

## Run it

| What | How |
|---|---|
| One slice | Start your coding agent in `src/Web` and ask for the UI of that slice |
| Every slice that is `Waiting` | `node src/Web/.build-kit/ralph-claude.js`. It asks for no permission, and commits and merges to `main` |

The other ways to run it, such as a local model or another agent, are the same as in [the backend kit](../../../.build-kit/README.md).

**The agent needs access to the whole repository**, not only to `src/Web`: the tests are in `tests/Web`, and it reads the grain interfaces in
`src/Features`. Claude Code has that. An agent that may only write in the folder it was started in, such as Codex with `--full-auto`, needs the
root added as a writable folder.

## What is in it

| File | What it is for |
|---|---|
| `CLAUDE.md` | The rules: where a page goes, which skill builds what, how to check it |
| `lib/prompt.md`, `lib/backend-prompt.md` | What the agent is told for a queued task, and for a slice the run loop picked |
| `lib/kit.json` | `pickupStatus`: the status this kit builds. `extraPaths`: folders outside `src/Web` that belong to it |
| `../.claude/skills` | The build skills. Those for the board are shared with the backend kit, in the root |
| The rest | The run loop, the same as in the backend kit |

**About `extraPaths`.** When a build fails, the run loop puts back the files it changed. It does that for `src/Web` and for these folders, which is how a
failed build leaves nothing behind in `tests/Web`. This is an addition to `lib/slice-git.js` and `lib/ralph.js` in both kits. The `update` command
of `@eventmodelers/cli` replaces those files, so keep the addition when you run it.
