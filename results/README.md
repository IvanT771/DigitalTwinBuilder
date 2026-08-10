# Benchmark results

`raw/` contains the immutable per-run measurements, assignments, metadata and
the original aggregate exports produced by Unity. `derived/` contains tables
recomputed by `scripts/analyze-results.py`; these files may be regenerated at
any time from `raw/`.

The primary comparison uses the public synthetic model generator. Its
authoring-effort series covers 10-258 objects and hierarchy depths 1-12. The
six-instance, three-type fixture remains the compact grouping and end-to-end
target. The article's primary evidence uses only these public synthetic inputs.

Key files for the manual-versus-tool comparison are:

- `raw/public_authoring_effort_raw.csv` - all 70 measured machine stages of the
  standard editor command, including output cardinalities, serialized-reference
  validity and confirmation that the template prefab was saved;
- `raw/public_manual_action_protocol.csv` - auditable UI-action counts;
- `raw/public_synthetic_authoring_effort_metadata.json` - Unity version,
  fixture seed, bootstrap seed and run parameters;
- `derived/authoring_effort_summary.csv` - medians, confidence intervals and
  calculated manual/tool time ranges.

Recompute all published aggregates with:

```powershell
python ./scripts/analyze-results.py --raw results/raw --output results/derived
```

Do not edit derived numbers manually. If a benchmark is rerun, retain its raw
CSV and metadata JSON so that seed, versions, warmups, measured runs and errors
remain auditable.

For the authoring-effort benchmark, the stopwatch starts after the output
folder is confirmed and before any output folder or graph is created. It stops
after `AssemblyTemplate.prefab` has been saved. Synthetic input construction
and removal of the previous repetition's output are outside the timed region.
