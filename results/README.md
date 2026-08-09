# Benchmark results

`raw/` contains the immutable per-run measurements, assignments, metadata and
the original aggregate exports produced by Unity. `derived/` contains tables
recomputed by `scripts/analyze-results.py`; these files may be regenerated at
any time from `raw/`.

The public clean-clone target is the six-instance, three-type synthetic
fixture. Drone files are retained as single-case research evidence, but the
corresponding FBX is intentionally not distributed because redistribution
rights have not been confirmed.

Recompute all published aggregates with:

```powershell
python ./scripts/analyze-results.py --raw results/raw --output results/derived
```

Do not edit derived numbers manually. If a benchmark is rerun, retain its raw
CSV and metadata JSON so that seed, versions, warmups, measured runs and errors
remain auditable.
