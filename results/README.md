# Benchmark results

`raw/` contains the immutable per-run measurements, assignments, metadata and
the original aggregate exports produced by Unity. `derived/` contains tables
recomputed by `scripts/analyze-results.py`; these files may be regenerated at
any time from `raw/`.

The primary comparison uses the public synthetic model generator. Its
authoring-effort series covers 10-258 objects and hierarchy depths 1-12. The
six-instance, three-type fixture remains the compact grouping and end-to-end
target. Measurements from the auxiliary transport object are retained as
secondary evidence, but the corresponding source model is intentionally not
distributed because redistribution rights have not been confirmed.

Key files for the manual-versus-tool comparison are:

- `raw/public_authoring_effort_raw.csv` - all 70 measured full generations;
- `raw/public_manual_action_protocol.csv` - auditable UI-action counts;
- `raw/public_synthetic_authoring_effort_metadata.json` - Unity version, seed
  and run parameters;
- `derived/authoring_effort_summary.csv` - medians, confidence intervals and
  calculated manual/tool time ranges.

Recompute all published aggregates with:

```powershell
python ./scripts/analyze-results.py --raw results/raw --output results/derived
```

Do not edit derived numbers manually. If a benchmark is rerun, retain its raw
CSV and metadata JSON so that seed, versions, warmups, measured runs and errors
remain auditable.
