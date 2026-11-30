# Silksong HealthBar

[![Repository checks](https://github.com/XiaoHaiiOvO/Silksong_HealthBar/actions/workflows/repository-checks.yml/badge.svg)](https://github.com/XiaoHaiiOvO/Silksong_HealthBar/actions/workflows/repository-checks.yml)

[中文](README.md) | **English**

Displays health bars for normal enemies and bosses in *Hollow Knight: Silksong*, plus numbers for the damage the player deals. Press `Home` to open the in-game configuration panel.

## Features

- Normal enemies get a world-space health bar that follows the target; bosses get a health bar fixed to the screen. Multiple bosses are arranged automatically.
- UI is created and shown only after the player actually deals damage. The mod does not scan the scene and does not pre-create a Canvas for every `HealthManager`.
- Damage redirection through `HealthManager.SendDamageTo` is handled correctly.
- Enemy health bars, boss health bars and damage numbers can each be turned off on their own. When the configuration is saved, existing UI is cleared or rebuilt immediately.
- Damage numbers use an object pool capped at 32 entries, so no Canvas or coroutine is created on every hit.
- Supports rectangular bars, rounded bars (cached at low resolution), custom fill textures from local PNG files, and separate background images for normal enemies and bosses.
- By default, transparent pixels around the edges of a custom fill texture are trimmed automatically. Without this, a bar could appear not to shrink on the first hit, or look empty before the enemy has died.
- Custom PNGs are limited to 8 MiB and at most `4096×4096`. The mod does not access the network.

## Installation

1. Install the maintained [BepInExPack for Silksong](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/BepInExPack_Silksong/) (BepInEx 5).
2. Put `Silksong_HealthBar.dll` in `BepInEx/plugins/HealthBar/`.
3. Optional: create a `Texture/` folder next to the DLL and add:
   - `HpBar.png`: normal enemy health bar fill;
   - `BG_Enemy.png`: normal enemy health bar background;
   - `HpBar_Boss.png`: boss health bar fill;
   - `BG_Boss.png`: boss health bar background.
4. Start the game. The configuration file is at `BepInEx/config/com.Xiaohai.HealthbarAndDamageShow.cfg`.

Correct folder layout:

```text
Hollow Knight Silksong/
└─ BepInEx/
   └─ plugins/
      └─ HealthBar/
         ├─ Silksong_HealthBar.dll
         └─ Texture/
            ├─ HpBar.png
            ├─ BG_Enemy.png
            ├─ HpBar_Boss.png
            └─ BG_Boss.png
```

`BepInEx/plugins`, `BepInEx/config` and `BepInEx/LogOutput.log` are generated automatically only after BepInEx has loaded successfully for the first time. If none of them appear, do not just create the `plugins` folder by hand; fix the BepInEx installation first. The native Linux version uses `run_bepinex.sh` from the maintained pack. When running the Windows version through Steam Proton, set the launch options to `WINEDLLOVERRIDES="winhttp=n,b" %command%`. For a video walkthrough, see this community-made [installation tutorial](https://www.youtube.com/watch?v=afsNVFw0tVM).

## Building from source

The repository does not include game assemblies, decompiled source or BepInEx binaries. Building requires a legitimately installed copy of the game and BepInEx 5 on your machine.

```powershell
Copy-Item Directory.Build.props.example Directory.Build.props
# Edit GameDir and BepInExDir in Directory.Build.props
dotnet build .\Silksong_HealthBar.sln -c Release
```

You can also pass the paths directly:

```powershell
dotnet build .\Silksong_HealthBar.sln -c Release `
  -p:GameDir='D:\Games\Hollow Knight Silksong' `
  -p:BepInExDir='D:\Games\Hollow Knight Silksong\BepInEx'
```

The output is at `Silksong_HealthBar/bin/Release/netstandard2.1/Silksong_HealthBar.dll`.

If `GameDir` is not set, the build falls back to public reference packages instead: stripped game assemblies from [Silksong.GameLibs](https://www.nuget.org/packages/Silksong.GameLibs), plus `BepInEx.Core` and `UnityEngine.Modules` from the BepInEx NuGet feed (see `NuGet.config`). This is what CI uses. A DLL built this way only proves the code compiles; test it in the real game before releasing. To compile against a different game version, pass `-p:SilksongGameLibsVersion=<package version>`.

```bash
dotnet build Silksong_HealthBar.sln -c Release -p:UseGameReferencePackages=true
```

## Current version compatibility

`v2.1.1` has been re-checked against the latest reference source and compiled successfully against the actual game assemblies. At startup the mod also checks for the following APIs. If any are missing, it logs a clear error and stops patching instead of failing silently:

- `HealthManager.TakeDamage(HitInstance)`
- `HealthManager.SendDamageTo`
- `HealthManager.hp`
- `HitInstance.IsHeroDamage`

After a game update, rebuild first, then run the in-game regression checklist in [CONTRIBUTING.md](CONTRIBUTING.md).

## Main settings

| Section | Setting | Default | Description |
| --- | --- | ---: | --- |
| Display | `ShowEnemyHealthBar` | `true` | Normal enemy health bars |
| Display | `ShowBossHealthBar` | `true` | Boss health bars |
| Display | `ShowDamageText` | `true` | Damage numbers |
| Display | `ConfigGUI_Hotkey` | `Home` | In-game settings hotkey |
| Display | `Language` | `zh` | Config panel language (a `Lang` file name such as `zh`, `en`, `th`) |
| DamageText | `CombineCombo` | `true` | Add rapid hits on the same target into one number |
| DamageText | `ComboWindow` | `0.6` | Seconds between hits that still count as one combo |
| DamageText | `ColorByAttackType` | `true` | Color numbers by attack type (`CriticalColor`, `ToolColor`, `SkillColor`) |
| HealthBar | `HideDelay` | `1.5` | Delay before the bar hides after a hit |
| HealthBar | `DamageTrailEnabled` | `false` | Lighter trail that drains after the fill on enemy and boss bars (off by default) |
| BossHealthBar | `HealthThreshold` | `105` | Use the boss style when max health is above this value |
| BossHealthBar | `BossMaxHealth` | `3000` | Highest plausible max health the overlay accepts |
| BossHealthBar | `ReshowOnPhaseChange` | `true` | Show the boss bar again when its health is restored, e.g. on a phase change |
| CustomTexture | `Enabled` | `false` | Enable custom fill textures |
| CustomTexture | `TrimTransparentMargins` | `true` | Trim transparent pixels around the fill texture |
| CustomTexture | `EnemyBackgroundEnabled` | `false` | Use `BG_Enemy.png` |
| CustomTexture | `BossBackgroundEnabled` | `false` | Use `BG_Boss.png` |

All other size, color, margin, font size, corner radius and position settings can be changed in the in-game panel or in the configuration file.

## Config panel languages

The panel ships with Chinese (`zh`), English (`en`) and Thai (`th`). To add or fix a language, create `Lang/<code>.lang` next to the DLL, for example `BepInEx/plugins/HealthBar/Lang/ja.lang`, with one `key = value` per line (UTF-8, `#` starts a comment, `\n` is a line break). Copy the keys from [`Silksong_HealthBar/Lang/en.lang`](Silksong_HealthBar/Lang/en.lang). A file named like a built-in language overrides only the keys it contains, and any missing key falls back to English. The new language appears as a button at the top of the panel.

## Development and security

- Contribution guidelines and test checklist: [CONTRIBUTING.md](CONTRIBUTING.md)
- Reporting security issues: [SECURITY.md](SECURITY.md)
- Changelog: [CHANGELOG.md](CHANGELOG.md)

## Author and license

Author: Xiaohai 小海 ([Bilibili](https://space.bilibili.com/2055787437))

Download: [Thunderstore](https://thunderstore.io/c/hollow-knight-silksong/p/XiaohaiMod/ShowDamage_HealthBar/)

The code in this project is released under the [MIT License](LICENSE). Redistributions and modifications must keep the copyright and license notice. The game and its assets are the property of their respective owners.
