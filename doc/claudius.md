# Building and maintaining Claudius

**English** · [Português (Brasil)](claudius.pt-BR.md)

Clone the repository with its video dependencies.

```sh
git clone --recurse-submodules https://github.com/csfreitas/claudius.git
cd claudius
```

## Engine and tests

See the [engine build instructions](BUILDING.md) and the [build workflow](../.github/workflows/main.yml) for platform dependencies. The engine keeps the upstream executable name, `augustus`.

Each test suite builds independently. For example, run these commands from the repository root.

```sh
cmake -S tests/campaign_localization -B build-metadata -DCMAKE_BUILD_TYPE=Debug
cmake --build build-metadata --config Debug
ctest --test-dir build-metadata -C Debug --output-on-failure
```

Use a separate build folder for each of `custom_messages_localization`, `empire_localization`, `xml_parser_depth`, `scenario_event_state` and `triumphal_arch`. CI runs all six suites in Debug and Release on Windows and Linux.

## Windows manager

Use a Visual Studio Developer PowerShell with Roslyn and .NET Framework. These tests use synthetic data and run without Caesar III.

```powershell
./tools/claudius/build.ps1 -Output $env:TEMP -Tests
& "$env:TEMP/PackTests.exe"
```

For the Windows package, configure the MSVC x64 SDL2 engine with `-DCLAUDIUS_WINDOWS_PACKAGE=ON`. Build it in Release. The engine embeds the expected asset hashes, so rebuild it after changing assets. Pass the folder containing `augustus.exe` and the two extracted SDL development folders to the packaging script. Choose a new destination.

```powershell
./tools/claudius/package.ps1 -Build "$PWD/build/Release" -Sdl "$PWD/ext/SDL2/SDL2-2.32.10" -Mixer "$PWD/ext/SDL2/SDL2_mixer-2.8.2" -Destination "$PWD/deploy/Claudius-Windows-x64"
python tests/asset_references/check.py
python tests/claudius/check_package.py deploy/Claudius-Windows-x64
```

`Claudius.exe --check-installation` checks the package without loading a player profile. It returns 0 on success, 1 for optional file warnings and 2 for a blocking error. **Check installation** in the launcher also checks the selected Caesar III folder and campaign. Update the version and Augustus base in `tools/claudius/Installation.cs` when preparing a release.

Extract the ZIP, run `Claudius.exe` and try a small translation. Check a translated message and an untranslated one. Update the pack, then remove it and check the original campaign again.

## Repository roles

- [Claudius](https://github.com/csfreitas/claudius) keeps the manager, engine changes, regression tests and CI together on `main`. Use short-lived `feature/*` and `fix/*` branches for contributions.
- Bring [Augustus](https://github.com/Keriew/augustus) updates into a temporary `sync/*` branch from `main`. Merge upstream `master` there, verify the features and tests, then advance `main` without rewriting published history.
- The [Augustus fork](https://github.com/csfreitas/augustus) tracks upstream on `master`. Prepare each upstream contribution on a fresh branch from that base. Transfer only the relevant implementation and describe the validation. Keep Claudius-specific tests, workflows and tools here.
