# Project instructions

Read [CHARTER.md](CHARTER.md) before planning, editing or reviewing. Its principles are non-negotiable. Then read the [roadmap](docs/releases/v1.0.0.md) for the order, the API rules and the lane rules.

## The name

**The engine is BloodVolt** (João, 2027-01-01). Write `BloodVolt` in text, and `bloodvolt` in an address or a folder.

- Use it in `README.md`, in the docs, and in what people see about the project. The logo and the icons are in `docs/images`: white `#ffffff` and red `#ff0000` on black, flat shapes, one red lightning bolt or drop in each icon.
- Public text follows [docs/positioning.md](docs/positioning.md): the promise, its proof, and what we do not claim.
- Keep `UnityEngine` for the API and its Blood package, and `engine` for the command. Games and scripts depend on both.
- The first working title is in no file. `node test/naming.mjs` checks this rule.

Find the project root from the script's own path with `pwd -P`, so that a rename of the folder breaks nothing.

## Working rules

1. The goal is the Unity API and performance. Keep names, argument order, argument names, defaults and property syntax as in Unity, so that a person or an AI can write the code from memory. When Unity has no API for a need, add a new capability that `engine api` finds: a public name with a `///` line of the words that a developer searches, and a line under `Own features` in `tools/cli/engine`.
2. Use the `prd-manager` skill before picking work: `node ~/.codex/skills/prd-manager/scripts/prd-board.mjs`. Follow the dependency order. Keep changes inside the active PRD.
3. **Clean room.** Do not read, copy or translate Unity source code: not the UnityCsReference repository, not a decompiled DLL, not package or built-in shader source. Allowed: the public documentation, `api/unity/api.json` (names and parameters) and measured results of `tools/oracle/run`.
4. Red first: a test that compares with Unity and fails, then the code. Record the real result beside each criterion. Leave unverified criteria open and name the blocker.
5. ThreeBlood is a pinned dependency (`tools/threeblood.version`). Do not edit `.tools/threeblood`. A missing feature or a bug there gets a minimal example in the PRD, and the coordinator fixes it in that repository.
6. Preserve other contributors' edits and stage files by path. Merge, deploy or publish only on request.
