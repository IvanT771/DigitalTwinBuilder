# Reproducibility protocol

## Scope

The public, fully runnable target is the synthetic fixture: six valid part
instances, three reference types and a type-level chain of three nodes/two
edges. The original drone model is not redistributed. Therefore the drone
experiment is provenance-preserving (checksum, protocol, raw observations and
assignments are available), but it is not independently reproducible without
the same legitimately obtained input file.

## Environment

- Unity: 6000.3.9f1 (`7a9955a4f2fa`)
- benchmark OS: Windows 11 (10.0.26200)
- CPU: AMD Ryzen 5 9600X, 6 cores
- GPU: NVIDIA GeForce RTX 4070 Ti SUPER
- RAM: 64 GB
- warmups: 5; measured runs: 50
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
6. Compare `results/derived/benchmark-summary.json`; 50/50 end-to-end runs
   must succeed, and the public Combined grouping must have F1=ARI=1.
7. Optionally run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File
   .\scripts\build-player.ps1` to check runtime/editor separation.

## Artifact meanings

- `*_raw.csv`: one row per measured run; no medians are substituted;
- `*_assignments.csv`: stable part ID, reference type and predicted type;
- `*_metadata.json`: versions, fixture checksum, seed and run counts;
- `drone_analysis_summary.csv`: median, bootstrap CI, F1 and ARI by scenario;
- `drone_scaling_summary.csv`: prefix timing summaries;
- `benchmark-summary.json`: machine-readable consolidated results.

F1 and ARI are recomputed from assignments. Confidence intervals are percentile
bootstrap intervals for the median. The analysis script uses only the Python
standard library and deterministic per-group seeds.

## Input and failure policy

The analyzer enumerates `MeshFilter` descendants. A part is admissible only if
the mesh is non-null and non-empty, a renderer is present, the object is active,
and all transform values are finite. Unsupported skinned/LOD input is blocking.
Admissible instances receive stable IDs; invalid candidates are excluded before
type grouping and asset generation. The generation contract fails before
writing output if blocking issues remain.

## Interpretation boundary

The grouping benchmark is not human authoring time. The end-to-end benchmark is
machine execution time on the public fixture, not a comparison with manual
work. The automatic graph is a deterministic type-level scaffold. No result
establishes physical synchronization, multi-product generality or a validated
technological assembly sequence.
