# Blood 0.0.23 probes

Run `node bench/language/probes.mjs` from the root. Each case replaces a reachable expression in one temporary game. `assert v.x == 0.0` passes. The remaining cases use a Copy struct V with a single f32 field.

| Source | Compiler result | Game spelling |
|---|---|---|
| `v + v`, `-v`, `v \| v`, `v == v` | invalid_operator or trait_impl | Resolve the Unity operator by signature |
| `v.x = 1` | type_mismatch | Supply a floating literal |
| `v.position`, `v.position().x = 2.0` | unknown_field, invalid_place | Read the getter and reject writes through a returned value |
| Two functions named pick | duplicate_definition | Select a suffixed function |
| Pass V to a Base parameter | type_mismatch | Rewrap the same handle id |
| `Vector3.new(1,2,3)`, `V.Inner {}` | unbound_name, type_mismatch | Qualify Unity names and flatten nested types |
| `v == null`, `v is V`, `v as V` | unbound_name, invalid_operator, syntax_error | Use Object equality and typed component tests |
| `out v`, `ref v`, `yield return null`, `a => a`, class declaration | syntax_error | Use mut, yieldReturn, a Blood closure and a struct |

The positive probes in `node test/language.mjs` build the [game](../../test/language/game/main.blood) and compare it with the Editor. The same command times the warm build's rewrite of 3,000 lines under the GPU lock. The measurement includes declaration discovery, hierarchy generation, parsing, rewriting, file output and source maps. It excludes the one-time build of the lowerer and Blood compilation of the resulting game.
