$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repositoryRoot
try {
    $trackedFiles = @(git -c core.quotepath=false ls-files)
    if ($LASTEXITCODE -ne 0) {
        throw 'git ls-files failed.'
    }

    $forbidden = @($trackedFiles | Where-Object { $_ -like '游戏源码参考/*' })
    if ($forbidden.Count -gt 0) {
        throw "Decompiled game sources are tracked:`n$($forbidden -join "`n")"
    }

    $sourceFiles = @($trackedFiles | Where-Object { $_ -match '\.(cs|csproj)$' })
    foreach ($path in $sourceFiles) {
        $matches = @(Select-String -LiteralPath $path -Pattern '[A-Za-z]:\\' -AllMatches)
        if ($matches.Count -gt 0) {
            throw "Hard-coded Windows path found in $path."
        }
    }

    [xml]$project = Get-Content -LiteralPath 'Silksong_HealthBar/Silksong_HealthBar.csproj' -Raw
    $projectVersion = [string]$project.Project.PropertyGroup.Version
    $pluginSource = Get-Content -LiteralPath 'Silksong_HealthBar/Plugin.cs' -Raw
    $match = [regex]::Match($pluginSource, 'PluginVersion\s*=\s*"([^"]+)"')
    if (!$match.Success -or $match.Groups[1].Value -ne $projectVersion) {
        throw "Plugin version and project version differ ($($match.Groups[1].Value) vs $projectVersion)."
    }

    Write-Host "Repository checks passed for $($trackedFiles.Count) tracked files."
}
finally {
    Pop-Location
}
