# Release synchronization

Preserve mod ID `in_shop_video_lounge` and the existing Workshop item recorded in docs/workshop-id.txt. Never create duplicate Workshop items for updates.

1. Update version, three-language documentation, native localization and Workshop metadata together. Keep repository, latest download and Workshop links reciprocal.
2. Run `./build.ps1 -GamePath "<Probably Stolen installation>" -Tests` and inspect the native permission scan.
3. Push reviewed source/package/docs to GitHub; publish a version tag and matching release ZIP. Download it again and verify SHA-256.
4. Update the existing Steam Workshop item and verify all three localized titles/descriptions and the bilingual cover.
5. Do not commit game assemblies, credentials, user configuration, saves or customer logs. Do not control user windows or restart the game.

## Build requirements

Windows, a local licensed game installation, and the Visual Studio C# compiler. The build references game assemblies without distributing them. Compiled package includes only this mod's own DLL. Headless Steam DPI probe additionally requires a local Steamworks SDK reference and a running Steam client; no native libraries are included in the repository.
