# Soul Zone Launcher

Open-source Windows client launcher and updater for **Soul Zone** (online multiplayer modification built on S.T.A.L.K.E.R. Anomaly).

## What it does
- Verifies local client files against the RSA-2048 signed patch manifest (`zone_mmo_patch_manifest.json`).
- Downloads and applies pure-data game updates without reinstalling the client.
- Manages optional NVIDIA Smooth Motion (RTX 40/50) driver profile flags via NVAPI.
- Provides a lightweight push-to-talk 3D proximity / radio voice bridge while playing.
- Launches `bin\AnomalyDX11AVX.exe` with the configured multiplayer parameters.

## Building from source
Requirements: Windows 10/11 (64-bit) with the [.NET SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet build SoulZone-Launcher.csproj -c Release
```

Output binary: `bin\Release\SoulZone-Launcher.exe`.

## Code Signing Policy
Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

- **Committers and reviewers:** Soul Zone project maintainers with write access to this repository.
- **Approvers:** Project owners approving tagged releases in SignPath.
- **Build system:** All signed binaries are built deterministically on GitHub-hosted `windows-latest` runners via `.github/workflows/release.yml` directly from tagged commits on `main`.
- **Privacy:** See [PRIVACY.md](PRIVACY.md).

## License
Licensed under the [MIT License](LICENSE).
