# DigitalTwinBuilder

DigitalTwinBuilder is a Unity editor pipeline for preparing a deterministic
draft of an interactive assembly scene. It analyzes an `L1` Unity hierarchy,
groups valid mesh instances into part types, creates markers/prefabs and builds
an editable type-level assembly graph with diagnostics.

The verified result is the **editor authoring core for a digital-twin draft**.
The project does not claim physical synchronization, telemetry, an inferred
technological assembly plan, or measured reduction of human labor time.

## Repository layout

- `unity/` — Unity 6000.3.9f1 project, editor tool, runtime, benchmarks and tests;
- `scripts/` — repeatable test, benchmark, analysis and player-build commands;
- `results/raw/` — all per-run timings and clustering assignments;
- `results/derived/` — aggregates recomputed from raw data;
- `docs/` — reproducibility notes, input manifest and supervisor summary.

## Requirements

- Windows 10/11;
- Unity `6000.3.9f1` with Windows Build Support;
- Git (Unity Package Manager resolves pinned xNode);
- Python 3.10+ only for recomputing tables; no third-party Python packages.

The public fixture is generated in-repository and requires no private FBX or
textures. Unity MCP is optional development tooling and is not required.

## Input contract (`L1`)

Select a root `GameObject` whose descendant parts use `MeshFilter` and
`MeshRenderer`, have finite transforms and stable names/hierarchy. Empty or
missing meshes, missing renderers, `SkinnedMeshRenderer` and LOD input are
reported as blocking and are not generated. Negative/non-unit scales are
reported as warnings. Re-run generation with the same input and settings to
obtain the same stable identifiers and manifest.

## Using the tool

1. Open `unity/` in Unity 6000.3.9f1.
2. Open `Tools > DigitalTwinBuilder`.
3. Select the root of the `L1` assembly scene and a grouping strategy.
4. Review preflight counts (`instances`, `types`) and blocking/warning issues.
5. Choose an output folder under `Assets` and an existing-output policy.
6. Run generation and inspect the reported graph, manifest and created assets.
7. Refine technological order, compatibility rules and user feedback manually.

The generated automatic chain contains `t` type nodes and `t-1` edges. It is a
deterministic editable scaffold, not an automatically recovered assembly plan.

## Tests

In the Editor, open `Window > General > Test Runner`, select EditMode and run
all tests. From PowerShell, with the Editor closed for this project:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\run-editmode-tests.ps1
```

Success means a zero process exit code, `failed="0"` and at least one passed
test in `results/test-reports/editmode-results.xml`. The detailed Unity log is
written to `results/test-reports/editmode-tests.log`.

## Benchmarks and raw-data analysis

Run the public analysis and end-to-end benchmarks, then recompute aggregates:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\run-benchmark.ps1
python ./scripts/analyze-results.py --raw results/raw --output results/derived
```

The analysis benchmark measures grouping only in microseconds. The end-to-end
benchmark separately measures preflight, asset/prefab generation and graph
validation in milliseconds. Every scenario has five warmups and 50 recorded
runs. Raw CSV, seed, versions, assignments and bootstrap settings are retained.

The private drone FBX is not distributed because its redistribution rights are
unconfirmed. Its SHA-256 and raw measurements are published for provenance;
the public six-instance/three-type fixture is the clean-clone reproducibility
target. See [reproducibility notes](docs/reproducibility.md) and the
[input manifest](docs/input-data-manifest.csv).

## Standalone build

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-player.ps1
```

The acceptance condition is a successful `StandaloneWindows64` player build
with no runtime reference to `UnityEditor`. Authoring remains an editor-only
workflow; the player contains only runtime interaction components.

## Known limitations

- one private drone case is evidence only for the stated controlled benchmark;
- grouping is heuristic when different engineering roles share all observed
  geometry/name/material features;
- the graph validates structure, reachability and cycles, not physical
  assemblability, tool access or optimal order;
- active user time and finished-scene quality have not been measured;
- physical telemetry and bidirectional synchronization are out of scope.

Code is licensed under MIT. Asset/package exceptions are listed in
`THIRD_PARTY_NOTICES.md`.
