# MulamFork

MulamFork is a community fork of MalumMenu v3.4.0 for Among Us. It is a C# mod built on BepInEx IL2CPP and Harmony.

**Credit:** Forked from [MalumMenu](https://github.com/scp222thj/MalumMenu) v3.4.0 by RicochetedOrb and its contributors. The upstream authors retain their respective attribution. MulamFork is not affiliated with or endorsed by Innersloth.

## Discord
-You can join the Discord server here, where you can interact with the community and drop suggestions or point out bugs. https://discord.gg/eJVM9BwTE8

## Requirements

- Windows
- .NET SDK 8.0.415 (pinned by `global.json`)
- Runtime target: Among Us v19.1.0 (build 2026.12.1)
- Compile-time game-library reference defaults to AmongUs.GameLibs.Steam 2026.9.29; set `AmongUsGameLibVersion=2026.12.1` when that package is available.
- Network access to the configured NuGet source on first restore

## Build

From the repository root:

```powershell
dotnet restore MalumMenu.sln
dotnet build MalumMenu.sln --configuration Release
```

The project writes the plugin to `src/bin/Release/net6.0/`. The project file also copies the build to `$(AmongUs)/BepInEx/plugins/` when the `AmongUs` MSBuild property is set; leave it unset for a build that does not touch a game installation.

There is no automated test project in this repository. A successful build checks compilation, not in-game behavior; validate against the matching game version before publishing a release.

## Project layout

- `src/Cheats/` — feature implementations and runtime state
- `src/Patches/` — Harmony patches for game methods
- `src/UI/` — menu, tabs, and shared UI utilities
- `src/Utilities/` — shared game and player helpers

## Contributing

Keep generated output, game binaries, local checkpoints, and investigation artifacts out of commits. Run the build above after code changes. Please preserve upstream license notices when modifying or redistributing code.

## Support

Please report MulamFork problems in this repository’s Issues tab. Include the fork version, a description of the problem, and relevant logs with personal information removed. The upstream MalumMenu maintainers do not support this fork. Please do not send fork-specific reports to their issue tracker or community.

## License and use

This fork is distributed under the GNU General Public License v3.0; see [LICENSE](LICENSE). Use only where permitted by the game’s terms and the rules of the lobby. The project is unofficial and comes with no guarantee of compatibility or support.
