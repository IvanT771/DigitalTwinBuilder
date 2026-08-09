# Unity EditMode validation

- Date: 2026-08-10 (Europe/Moscow)
- Unity: 6000.3.9f1
- Mode: EditMode
- MCP job: `c4b2596ec1364f45a065a4d40a878c81`
- Result: **18 passed, 0 failed, 0 skipped**
- Duration: 3.8000788 s

The run used the local Unity working project from which the public `unity/`
tree was prepared. Public-only removals concern unlicensed presentation/sample
assets and do not change the tested C# assemblies.

A second batch-mode launch against `unity/` was attempted while the interactive
Editor remained open. That process could not acquire `LicenseClient-Ivan` and
was stopped before the test runner started; it is an environment/licensing
conflict, not a failed test. Close interactive Unity instances before using the
CLI command below.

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
- clustering metrics, semantic role separation and copied-resource geometry
  grouping behave as expected.

The reproducible CLI command writes the canonical NUnit XML report to
`results/test-reports/editmode-results.xml`; see the root README.
