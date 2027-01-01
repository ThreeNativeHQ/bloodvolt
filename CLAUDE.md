# Project instructions

Read [CHARTER.md](CHARTER.md) before planning, editing or reviewing. Its principles are non-negotiable. Then read the [roadmap](ROADMAP.md) for the order, the API rules and the lane rules.

## The name is temporary

**The folder name of this project is a working title and a joke. It will change.** The name is allowed in two places only:

- `README.md`: the title, the text and the clone command.
- The address of the GitHub repository, in any file.

Use it nowhere else:

- Not in code: no function, type, variable, namespace, package, file, folder, asset or test name.
- Not in output: no log text, error message, window title, page title or build artifact.
- Not in other names: no branch, tag, commit message, PRD, container, temp folder, lock, service or environment variable.

Say `UnityEngine` for the API and its Blood package, and "this engine" in text. Find the project root from the script's own path, so that a rename of the folder breaks nothing. `node test/naming.mjs` checks this rule.

## Working rules

1. The goal is the Unity API and performance. Keep names, argument order, argument names, defaults and property syntax as in Unity, so that a person or an AI can write the code from memory. When Unity has no API for a need, add a new capability that `engine api` finds: a public name with a `///` line of the words that a developer searches, and a line under `Own features` in `tools/cli/engine`.
2. Use the `prd-manager` skill before picking work: `node ~/.codex/skills/prd-manager/scripts/prd-board.mjs`. Follow the dependency order. Keep changes inside the active PRD.
3. **Clean room.** Do not read, copy or translate Unity source code: not the UnityCsReference repository, not a decompiled DLL, not package or built-in shader source. Allowed: the public documentation, `api/unity/api.json` (names and parameters) and measured results of `tools/oracle/run`.
4. Red first: a test that compares with Unity and fails, then the code. Record the real result beside each criterion. Leave unverified criteria open and name the blocker.
5. ThreeBlood is a pinned dependency (`tools/threeblood.version`). Do not edit `.tools/threeblood`. A missing feature or a bug there gets a minimal example in the PRD, and the coordinator fixes it in that repository.
6. Preserve other contributors' edits and stage files by path. Merge, deploy or publish only on request.
