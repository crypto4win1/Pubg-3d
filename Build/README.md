# Build output folder

`IRONFRONT3D.apk` is produced here by:

- **GitHub Actions** (`.github/workflows/build-android.yml`) → download from the
  run's **Artifacts** section, **or**
- Unity menu **IRON FRONT → Build Android APK** (or File → Build Settings).

APK / AAB files are **not committed** (see `.gitignore`) — binaries do not
belong in a Git repository and a fake/empty "APK placeholder" would be
misleading. If you build locally, keep the file here; it stays untracked.
