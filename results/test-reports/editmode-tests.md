# Unity EditMode validation

- Date: 2026-08-10 (Europe/Moscow)
- Unity: 6000.3.9f1
- Mode: EditMode
- Runner: clean public project, Unity batchmode
- Result: **19 passed, 0 failed, 0 skipped**
- Duration: 2.8414425 s

The run used the public `unity/` tree directly. Unity returned process exit code
0 and wrote the NUnit report to
[`editmode-results.xml`](editmode-results.xml).

## Covered checks

- end-to-end draft generation creates a type-level chain and preserves every
  valid instance;
- blocking invalid input creates neither markers nor graph nodes;
- two runs produce the same result manifest;
- graph serialization retains connector paths and object references;
- cycles and unreachable steps are detected;
- the runtime assembly has no `UnityEditor` reference;
- null/empty mesh, missing renderer, skinned mesh and LOD input are excluded;
- identifiers and name canonicalization are stable;
- nested model hierarchies create a connector prefab for every detected type;
- clustering metrics, semantic role separation and copied-resource geometry
  grouping behave as expected.

The reproducible CLI command is documented in the root README.
