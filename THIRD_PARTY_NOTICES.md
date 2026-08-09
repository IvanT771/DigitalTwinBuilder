# Third-party notices

The repository's original DigitalTwinBuilder code and the public synthetic
fixture are distributed under the root MIT license. Unity packages remain
subject to their own licenses.

| Dependency | Source | Version | License/status |
|---|---|---:|---|
| xNode | <https://github.com/Siccity/xNode> | commit `d6effd70f5574369e3415c423ef3e621ea309564` | MIT |
| Unity packages and modules | <https://docs.unity3d.com/Manual/Packages.html> | locked in `unity/Packages/packages-lock.json` | Unity package-specific terms |
| Unity Test Framework | Unity Package Manager | 1.6.0 | Unity package-specific terms |

Not distributed in this public tree:

- `SM_Drone2.fbx`, its textures, and the assembly-room assets: redistribution
  rights have not been confirmed;
- QuickOutline and its sample assets: the project no longer depends on it and
  the local copy is excluded pending license confirmation;
- the legacy RotatorGrab arrow FBX, UI images and example prefab: the public
  tree retains only the source scripts and uses no unverified presentation
  asset;
- Unity MCP: optional development tooling only; it is not a production or
  reproducibility dependency.

Before adding a new asset or dependency, record its source, exact version and
redistribution license in this file.
