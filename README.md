# Silksong HealthBar / 丝之歌血条

[![Repository checks](https://github.com/XiaoHaiiOvO/Silksong_HealthBar/actions/workflows/repository-checks.yml/badge.svg)](https://github.com/XiaoHaiiOvO/Silksong_HealthBar/actions/workflows/repository-checks.yml)

**中文** | [English](README.en.md)

为《Hollow Knight: Silksong》显示普通敌人/BOSS 血条与玩家造成的伤害数字。按 `Home` 打开游戏内配置面板。

English: Displays enemy and boss health bars plus damage numbers caused by the player. Press `Home` to open the in-game configuration panel.

## 功能

- 普通敌人采用跟随目标的世界空间血条，BOSS 采用屏幕固定血条；多个 BOSS 自动排列。
- 只在玩家实际造成伤害后创建和显示 UI，不扫描场景，也不会为所有 `HealthManager` 预创建 Canvas。
- 正确支持 `HealthManager.SendDamageTo` 的伤害重定向。
- 血条、BOSS 血条和伤害数字可独立关闭；配置保存后立即清理或重建已有 UI。
- 伤害数字使用上限为 32 的对象池，避免每次命中创建 Canvas 和协程。
- 支持矩形、低分辨率缓存圆角、本地 PNG 自定义材质，以及普通敌人/BOSS 独立背景图。
- 自定义填充图默认自动裁掉外围透明像素，避免血条首次受击看似不减少、未死亡就提前显示为空。
- 自定义 PNG 限制为 8 MiB、最大 `4096×4096`，无网络访问。

## 安装

1. 安装维护中的 [BepInExPack for Silksong](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/BepInExPack_Silksong/)（BepInEx 5）。
2. 将 `Silksong_HealthBar.dll` 放入 `BepInEx/plugins/HealthBar/`。
3. 可选：在 DLL 同目录创建 `Texture/`，放入：
   - `HpBar.png`：普通敌人血条填充；
   - `BG_Enemy.png`：普通敌人血条背景；
   - `HpBar_Boss.png`：BOSS 血条填充；
   - `BG_Boss.png`：BOSS 血条背景。
4. 启动游戏。配置文件位于 `BepInEx/config/com.Xiaohai.HealthbarAndDamageShow.cfg`。

正确目录结构：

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

首次成功加载 BepInEx 后才会自动生成 `BepInEx/plugins`、`BepInEx/config` 和 `BepInEx/LogOutput.log`。如果这些项目都没有出现，不要只手动创建 `plugins` 文件夹，应先修复 BepInEx 安装。Linux 原生版使用维护包内的 `run_bepinex.sh`；通过 Steam Proton 运行 Windows 版时，可在启动参数中设置 `WINEDLLOVERRIDES="winhttp=n,b" %command%`。英文视频教程可参考社区制作的 [installation tutorial](https://www.youtube.com/watch?v=afsNVFw0tVM)。

## 从源码构建

仓库不包含游戏程序集、反编译源码或 BepInEx 二进制文件。构建时需要本地合法安装的游戏和 BepInEx 5。

```powershell
Copy-Item Directory.Build.props.example Directory.Build.props
# 编辑 Directory.Build.props 中的 GameDir 与 BepInExDir
dotnet build .\Silksong_HealthBar.sln -c Release
```

也可直接传入路径：

```powershell
dotnet build .\Silksong_HealthBar.sln -c Release `
  -p:GameDir='D:\Games\Hollow Knight Silksong' `
  -p:BepInExDir='D:\Games\Hollow Knight Silksong\BepInEx'
```

输出位于 `Silksong_HealthBar/bin/Release/netstandard2.1/Silksong_HealthBar.dll`。

未设置 `GameDir` 时，构建会改用公开的引用包：[Silksong.GameLibs](https://www.nuget.org/packages/Silksong.GameLibs) 提供裁剪后的游戏程序集，`BepInEx.Core` 与 `UnityEngine.Modules` 来自 BepInEx NuGet 源（见 `NuGet.config`）。CI 即使用此方式。这样生成的 DLL 只能证明代码可以编译，发布前仍需实机测试。如需针对其他游戏版本编译，可传入 `-p:SilksongGameLibsVersion=<包版本>`。

```bash
dotnet build Silksong_HealthBar.sln -c Release -p:UseGameReferencePackages=true
```

## 当前版本兼容性

`v2.1.1` 已按最新参考源码重新核对并针对实际游戏程序集成功编译。启动时还会检查以下 API，缺失时会记录明确错误并停止补丁，避免静默异常：

- `HealthManager.TakeDamage(HitInstance)`
- `HealthManager.SendDamageTo`
- `HealthManager.hp`
- `HitInstance.IsHeroDamage`

实际游戏版本更新后，请先重新执行构建，再按 [CONTRIBUTING.md](CONTRIBUTING.md) 的清单进行实机回归。

## 主要配置

| 分组 | 配置 | 默认值 | 说明 |
| --- | --- | ---: | --- |
| Display | `ShowEnemyHealthBar` | `true` | 普通敌人血条 |
| Display | `ShowBossHealthBar` | `true` | BOSS 血条 |
| Display | `ShowDamageText` | `true` | 伤害数字 |
| Display | `ConfigGUI_Hotkey` | `Home` | 游戏内设置热键 |
| Display | `Language` | `zh` | 配置面板语言（`Lang` 文件名，如 `zh`、`en`、`th`） |
| DamageText | `CombineCombo` | `true` | 合并同一目标的连击伤害数字 |
| DamageText | `ComboWindow` | `0.6` | 连击合并时间窗口（秒） |
| DamageText | `ColorByAttackType` | `true` | 按攻击类型区分颜色（`CriticalColor`、`ToolColor`、`SkillColor`） |
| HealthBar | `HideDelay` | `1.5` | 命中后自动隐藏延迟 |
| HealthBar | `DamageTrailEnabled` | `false` | 普通与 BOSS 血条的延迟掉血效果（默认关闭） |
| BossHealthBar | `HealthThreshold` | `105` | 最大血量大于该值时使用 BOSS 样式 |
| BossHealthBar | `BossMaxHealth` | `3000` | 覆盖层接受的最大合理血量 |
| BossHealthBar | `ReshowOnPhaseChange` | `true` | BOSS 血量恢复（如转阶段）时自动重新显示血条 |
| CustomTexture | `Enabled` | `false` | 启用自定义填充材质 |
| CustomTexture | `TrimTransparentMargins` | `true` | 裁掉填充图外围透明像素 |
| CustomTexture | `EnemyBackgroundEnabled` | `false` | 使用 `BG_Enemy.png` |
| CustomTexture | `BossBackgroundEnabled` | `false` | 使用 `BG_Boss.png` |

其余尺寸、颜色、边距、字号、圆角与位置配置可在游戏内面板或配置文件中修改。

## 配置面板语言

面板内置中文（`zh`）、英文（`en`）和泰文（`th`）。如需新增或修改语言，在 DLL 同目录创建 `Lang/<代码>.lang`，例如 `BepInEx/plugins/HealthBar/Lang/ja.lang`，每行一个 `key = value`（UTF-8，`#` 开头为注释，`\n` 表示换行）。键名可参考 [`Silksong_HealthBar/Lang/en.lang`](Silksong_HealthBar/Lang/en.lang)。与内置语言同名的文件只覆盖其中包含的键，缺少的键回退到英文。新语言会以按钮形式出现在面板顶部。

## 开发与安全

- 贡献规范与测试清单：[CONTRIBUTING.md](CONTRIBUTING.md)
- 安全问题报告：[SECURITY.md](SECURITY.md)
- 更新记录：[CHANGELOG.md](CHANGELOG.md)

## 作者与许可

作者：Xiaohai 小海（[Bilibili](https://space.bilibili.com/2055787437)）

下载：[Thunderstore](https://thunderstore.io/c/hollow-knight-silksong/p/XiaohaiMod/ShowDamage_HealthBar/)

本项目代码按 [MIT License](LICENSE) 发布，二次发布与修改须保留版权与许可声明。游戏及其资源版权归原权利人所有。
