# Reproducibility protocol

## Scope

The primary public target is the synthetic authoring-effort generator. It
creates controlled 3D models with 10-258 objects and hierarchy depths 1-12. It
measures the machine stage of the same command used by the editor window: output
folders and graph creation, root marker setup, `BuildDraft`, output validation,
manifest writing and template-prefab persistence. A separate six-instance,
three-type fixture covers grouping and compact end-to-end checks. These public
synthetic inputs are independently runnable from a clean clone.

## Environment

- Unity: 6000.3.9f1 (`7a9955a4f2fa`)
- benchmark OS: Windows 11 (10.0.26200)
- CPU: AMD Ryzen 5 9600X, 6 cores
- GPU: NVIDIA GeForce RTX 4070 Ti SUPER
- RAM: 64 GB
- authoring effort: 1 warmup and 7 measured runs per condition, 10 conditions
- grouping/end-to-end fixture: 5 warmups and 50 measured runs
- fixture seed: 20260810
- bootstrap resamples: 2000; bootstrap seed: 20260803

Package versions are fixed in `unity/Packages/manifest.json` and
`unity/Packages/packages-lock.json`. Unity MCP is not needed for tests or
benchmarks.

## Clean-clone procedure

1. Clone the repository and open `unity/` with Unity 6000.3.9f1.
2. Wait for Package Manager resolution and script compilation.
3. With the interactive Editor closed, run `powershell.exe -NoProfile
   -ExecutionPolicy Bypass -File .\scripts\run-editmode-tests.ps1`.
4. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File
   .\scripts\run-benchmark.ps1`.
5. Independently run `python ./scripts/analyze-results.py`.
6. Confirm that the generated NUnit XML contains 25 passed and 0 failed tests.
7. Compare `results/derived/benchmark-summary.json`; 50/50 compact end-to-end
   runs and all 70 authoring-effort runs must succeed. The authoring series must
   cover 10-258 objects and depths 1, 3, 5, 8 and 12.
8. Optionally run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File
   .\scripts\build-player.ps1` to check runtime/editor separation.

## Artifact meanings

- `*_raw.csv`: one row per measured run; no medians are substituted;
- `*_assignments.csv`: stable part ID, reference type and predicted type;
- `*_metadata.json`: versions, fixture checksum, seed and run counts;
- `public_manual_action_protocol.csv`: explicit manual and assisted UI actions;
- `authoring_effort_summary.csv`: machine-stage medians and calculated time ranges;
- `benchmark-summary.json`: machine-readable consolidated results.

Confidence intervals are percentile bootstrap intervals for the median. The
analysis script uses only the Python standard library and deterministic
per-group seeds.

## Input and failure policy

The analyzer enumerates `MeshFilter` descendants. A part is admissible only if
the mesh is non-null and non-empty, a renderer is present, the object is active,
and all transform values are finite. Missing geometry/renderers and inactive
parts are excluded with warnings. Unsupported skinned/LOD input, skew,
non-uniform world scale, a negative transform determinant and non-finite
transforms are blocking. The generation contract fails before writing output if
blocking issues remain. A successful run validates exactly `n` markers, `n`
socket connectors, `n` connectable details, `3t+3` generated asset paths and
all serialized references.

## Interpretation boundary

The stopwatch starts after the user has confirmed the output folder and before
the first output folder or graph is created. It stops after
`AssemblyTemplate.prefab` has been saved. Synthetic input creation and deletion
of the previous repetition's output are outside this timed region. Manual time
is calculated from the declared 2-5 second duration per UI action. The manual
action protocol is a calculated lower bound, not a user timing study, and it
does not estimate an individual error probability. The automatic graph is a
deterministic type-level scaffold. No result establishes physical
synchronization, multi-product generality or a validated technological assembly
sequence.
