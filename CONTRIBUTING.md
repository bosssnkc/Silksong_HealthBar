# Contributing

## 开发环境

1. 使用你合法安装的《Hollow Knight: Silksong》与 BepInEx 5。
2. 复制 `Directory.Build.props.example` 为 `Directory.Build.props` 并填写本机路径。
3. 执行 `dotnet build .\Silksong_HealthBar.sln -c Release`。
4. 不要提交游戏 DLL、反编译源码、存档、日志或个人绝对路径。

## 提交前检查

```powershell
pwsh -File .\scripts\verify-repository.ps1
dotnet build .\Silksong_HealthBar.sln -c Release
```

实机至少覆盖以下路径：

- 普通敌人首次受击、连续受击、死亡与自动隐藏；
- BOSS 首次受击、多 BOSS 排列、阶段切换与死亡；
- `SendDamageTo` 重定向目标的血量与伤害数字；
- 三个显示开关的独立启停与配置保存；
- 矩形、圆角、自定义材质缺失/有效/过大文件；
- 切换场景和卸载插件后无残留 UI、异常或明显句柄增长。

提交问题时请附游戏版本、BepInEx 版本、模组版本以及相关日志片段；请先删除凭证和个人路径。
