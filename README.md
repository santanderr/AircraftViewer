# AircraftViewer

<img width="2559" height="1281" alt="image" src="https://github.com/user-attachments/assets/0625b318-30f3-42cc-a995-3714ec312cae" />

A C# Flight tracker based on a Java project i've done in college. Collects ADS-B data and flight information from the OpenSky network.
The project is still in development.

## Aircraft types

OpenSky's live data doesn't include aircraft types, so the app looks them up in OpenSky's aircraft database. On first start it downloads that file (about 110 MB) from OpenSky and keeps it in your user data folder. There is nothing to set up.

To use your own copy instead, for example on a computer without internet access, see [README_GET_THE_CSV.txt](AircraftViewer/Assets/README_GET_THE_CSV.txt).

## Versioning

Version numbers are automatic. Every push to `main` that builds gets a new `vX.Y.Z` git tag, and the app takes its version from the latest tag. The commit messages since the previous tag decide the bump:

| Commit message | Bump |
| --- | --- |
| `feat: ...` | Minor (1.0.2 to 1.1.0) |
| `feat!: ...` or a `BREAKING CHANGE:` footer | Major (1.1.0 to 2.0.0) |
| Anything else | Patch (1.0.2 to 1.0.3) |
