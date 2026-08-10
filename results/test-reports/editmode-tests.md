# Unity EditMode validation

- Date: 2026-08-10 (Europe/Moscow)
- Unity: 6000.3.9f1
- Mode: EditMode
- Runner: connected Unity Editor, mirrored working project
- MCP job: `d3a67d8dc77e4777acbab57925df75c1`
- Result: **24 passed, 0 failed, 0 skipped**

The tested scripts and tests are mirrored in the public `unity/` tree. A
separate public-project batchmode attempt was not accepted as evidence because
Unity Licensing Client disconnected before creating a new NUnit XML report;
the older 19-test XML was removed instead of being presented as current.

## Covered checks

- end-to-end draft generation creates a type-level chain and preserves every
  valid instance;
- blocking invalid input creates neither markers nor graph nodes;
- two runs produce the same result manifest;
- graph serialization retains connector paths and object references;
- cycles and unreachable steps are detected;
- the runtime assembly has no `UnityEditor` reference;
- null/empty mesh and missing renderer candidates are excluded;
- skew, non-uniform scale, a negative determinant, skinned mesh and LOD input
  block generation without partial output;
- content-based identifiers and name canonicalization are stable;
- nested model hierarchies create a connector prefab for every detected type;
- a successful draft contains exactly `n` markers, `n` sockets, `n`
  connectable details and `3t+3` generated assets with valid references;
- geometries with equal counts and bounds but different vertex content are not
  merged.

The reproducible CLI command, which creates a fresh NUnit XML report when the
local Unity license is available, is documented in the root README.
