# Eternity Craft Launcher (ECL)

**English** · [简体中文](README.zh-CN.md)

A native, lightweight launcher for Minecraft: Java Edition. C++ does the throughput,
Java does the runtime, C# does the UI and the orchestration.

> **Version 1.0.0** — vanilla, Fabric, Quilt, Forge and OptiFine all install and launch;
> OptiFine can ride on Forge. Per-version mod management, Modrinth search-and-install,
> a self-extracting installer, and a portable mode that keeps settings next to the exe.

---

## Which file do I download?

| File | Size | Who it's for |
|---|---|---|
| **`ECL-Setup.exe`** ← recommended | ≈ 2.6 MB | **Start here.** Double-click to install. If .NET is missing it opens the official download page for you, then launches. |
| `EternityCraftLauncher-single/ECL.exe` | ≈ 59 MB | Portable. Carries its own runtime — copy it to a USB stick and run it anywhere. |
| `EternityCraftLauncher-lite/ECL.exe` | ≈ 1.9 MB | Single file, but **you must install .NET 10 Desktop Runtime** yourself. |

> If you see *"You must install .NET Desktop Runtime"*, you grabbed one of the last two.
> Use `ECL-Setup.exe` instead, or install the runtime from `aka.ms/dotnet/app-launch-failed`.

Requirements: Windows 10 1809 or newer, 64-bit. Java is detected automatically
(and downloaded if missing).

## What it does

- **Vanilla / Fabric / Quilt / Forge / OptiFine** — install and launch, with the loader
  metadata fetched from the official hosts (BMCLAPI mirror optional).
- **Per-version isolation** — each version gets its own `saves/`, `mods/` and
  `options.txt`, so two installs never fight over the same world.
- **Mods** — search Modrinth, install in one click (required dependencies included);
  disable by renaming to `.jar.disabled`; removing moves to `mods/.ecl-trash/` instead
  of deleting.
- **Themes** — three families plus an experimental "liquid glass" (dark translucent panes
  with a lit top edge), each with five accents and an opacity slider.
- **Themes** — three families plus an experimental "liquid glass" (dark translucent panes
  with a lit top edge), each with five accents and an opacity slider.
- **Update check** — installed jars are hashed and looked up on Modrinth; outdated ones
  get a badge and a one-click update, with the replaced jar moved to `mods/.ecl-trash/`.
- **Resource packs, shaders and data packs** — same page as mods, switched with a
  segmented control; disable by renaming, remove to `.ecl-trash`.
- **Pre-install confirmation** — installing from Modrinth first lists the mod plus every
  required dependency with sizes, and waits for a click.
- **Pre-install confirmation** — installing from Modrinth first lists the mod plus every
  required dependency with sizes, and waits for a click.
- **Modrinth modpacks** — `.mrpack` import: reads `modrinth.index.json`, verifies every
  file's SHA-1, skips files already present, and merges `overrides/` + `client-overrides/`
  into the profile. If the profile a pack needs does not exist yet, it is built first
  (vanilla → loader → libraries/assets), and the dialog says how much that adds.
- **Adopt an existing `.minecraft`** — point it at a folder you already have instead of
  re-downloading 700 MB. Nothing is copied or moved.
- **Pre-launch integrity check** — every start verifies the file list (existence + size)
  and repairs what is missing before the JVM comes up.
- **Crash analysis** — the English stack trace is turned into a plain explanation plus a
  concrete next step (out of memory, mixin conflict, corrupt chunk, bad Java, ...).
- **Diagnostics bundle** — logs, crash reports and settings in one redacted zip.

## Microsoft sign-in needs your own `client_id`

The source ships with **no bundled application id**. Register your own Azure app once
(public client, `http://localhost` redirect, "allow public client flows" = yes, then apply
for the Minecraft API permission at `aka.ms/mce-reviewappid`) and paste the
*Application (client) ID* into **Settings → Microsoft account**.

Why: shipping Microsoft's own launcher id in a public repository means impersonating
their application — see [NOTICE](NOTICE) and the Chinese README for the full story.
Offline accounts, LittleSkin and local skins work with no configuration at all.

## Languages

The launcher ships in **English (US)**; Chinese is one click away in
**Settings → Interface language**. The first-run agreement opens in English (US) too and
can be switched from its own language picker (6 built-in translations, plus optional
`terms/<code>.json` files you can drop into the data folder).

## Building

```bat
AllRebuild.bat              :: full build: native core, Java probe, UI, dist, installer, self-test
AllRebuild.bat --no-bump    :: same, without advancing the version number
scripts\build_all.bat       :: C# only, much faster
scripts\version.bat         :: show / bump the version
```

Toolchain: MSVC (C++20), JDK 8 (`--release 8`, it has to run *on* old JVMs to probe them),
.NET 10 SDK. The scripts locate Visual Studio and the Windows SDK themselves.

## Writing addons

Theme packs and C# plugins are supported through three APIs — **ECL Interface API**
(`addon.json`), **ECL Addition API** (`IEclAddon`) and **ECLUi C# API** (`IEclUiExtension`).

- English reference: [docs/ADDONS.md](docs/ADDONS.md)
- Full guide (Chinese): [docs/ADDONS.zh-CN.md](docs/ADDONS.zh-CN.md)
- Copy-paste example: [samples/aurora-theme/](samples/aurora-theme/addon.json)

## Open source scope and licence

**Mozilla Public License 2.0** — see [LICENSE](LICENSE) and [NOTICE](NOTICE).

MPL is *file-level* copyleft: if you modify a file, that file must be published under the
same licence with the copyright notice kept. Files you never touch can stay closed, and
new files can be under any licence — which is exactly why GPL was not an option here.

| What | Published? |
|---|---|
| `src/ECL.Launcher/**` (UI, install, mods, versions, crash analysis) | ✅ |
| `src/ECL.Native/include/ecl_native.h` (C ABI) | ✅ |
| `src/ECL.Runtime/**` (Java probe + launch wrapper) | ✅ |
| `tools/**`, `scripts/**`, `AllRebuild.bat` | ✅ |
| `src/ECL.Native/src/**` (native download/unzip implementation) | ❌ |
| `Services/MicrosoftAuthService.cs`, `Dpapi.cs`, `Account.cs`, `AuthlibInjector.cs` | ❌ |

The published tree is generated by `scripts/export-public.sh` (exclusion list:
`scripts/public-exclude.txt`); it runs a leak check for the official client id, tokens and
private key material before anything is written.

Because of the closed modules, **the published tree does not compile as-is** — you would
need to supply your own sign-in service and native DLL. The interfaces and all call sites
are visible.

If you borrow code: keep the notices, say where it came from, and publish your changes.
`NOTICE` contains a copy-paste attribution block.

## Trademarks

Minecraft is a trademark of Mojang Studios. This project is not affiliated with Mojang or
Microsoft, and it does not bundle or redistribute any game files — everything is fetched
from Mojang, FabricMC and MinecraftForge at runtime.

---

[简体中文文档（含完整架构说明与踩坑记录）→](README.zh-CN.md)
