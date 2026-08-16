# Deployment

Use dedicated game server processes, API/control plane, PostgreSQL, Redis and object
storage/CDN.

## Android build (client)

Requirements:
- Godot 4.7.1 export templates installed (from the Godot release `.tpz`, under
  `~/Library/Application Support/Godot/export_templates/4.7.1.stable/`)
- JDK 21+ (`brew install openjdk`)
- Android SDK command-line tools + packages:
  `platform-tools`, `platforms;android-34`, `build-tools;34.0.0`
- Android SDK path and Java SDK path set in Godot editor settings
  (`export/android/android_sdk_path`, `export/android/java_sdk_path`)

Build (debug, auto-signed with a generated keystore):

```
cd moba-game-client
godot --headless --path . --export-debug "Android" build/android/moba-game-client.apk
```

Artifacts go to `moba-game-client/build/android/` (git-ignored). The debug APK is
signed with `build/android/debug.keystore` (alias `androiddebugkey`, pass `android`).

For a release build, generate a production keystore, configure
`export/android/release_keystore*` in the preset, and use `--export-release`.

## Server deployment (planned)

- Containerize the server (`moba-game-server/Dockerfile` exists).
- Run behind a load balancer; rooms are stateless-ish per match.
- PostgreSQL for persistence, Redis for ephemeral coordination, object storage/CDN
  for large assets. See `docs/operations/monitoring.md`.
