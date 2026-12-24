# AircraftViewer

<img width="2559" height="1281" alt="image" src="https://github.com/user-attachments/assets/0625b318-30f3-42cc-a995-3714ec312cae" />

A C# Flight tracker based on a Java project i've done in college. Collects ADS-B data and flight information from the OpenSky network.
The project is still in development.

## Versioning

Version numbers are automatic. Every push to `main` that builds gets a new `vX.Y.Z` git tag, and the app takes its version from the latest tag. The commit messages since the previous tag decide the bump:

| Commit message | Bump |
| --- | --- |
| `feat: ...` | Minor (0.1.0 to 0.2.0) |
| `feat!: ...` or a `BREAKING CHANGE:` footer | Major (1.2.0 to 2.0.0), or minor while the version is below 1.0.0 |
| Anything else | Patch (0.1.0 to 0.1.1) |

To move to 1.0.0, push the tag yourself: `git tag v1.0.0 && git push origin v1.0.0`.
