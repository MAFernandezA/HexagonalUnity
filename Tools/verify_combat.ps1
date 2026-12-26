# Execute the actual combat core against lightweight Unity doubles and the current design assets.
# Requires a local .NET 10 SDK. No project restoration or Unity editor session is required.
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$sdkLine = dotnet --list-sdks | Where-Object { $_ -match '^10\.0\.\d+ \[' } | Select-Object -Last 1
if ($sdkLine -notmatch '^([^ ]+) \[(.+)\]$') {
    throw 'Se requiere un SDK local de .NET 10 para las comprobaciones aisladas.'
}
$sdkVersion = $Matches[1]
$sdkDirectory = $Matches[2]
$dotnetDirectory = Split-Path -Parent $sdkDirectory
$compiler = Join-Path $sdkDirectory "$sdkVersion/Roslyn/bincore/csc.dll"
$referenceDirectory = Get-ChildItem (Join-Path $dotnetDirectory 'packs/Microsoft.NETCore.App.Ref') -Directory |
    Where-Object Name -Like '10.*' |
    Sort-Object { [version]$_.Name } -Descending |
    Select-Object -First 1
if (-not $referenceDirectory) { throw 'Faltan las referencias de .NET 10.' }
$references = Join-Path $referenceDirectory.FullName 'ref/net10.0'
$scratch = Join-Path ([IO.Path]::GetTempPath()) ('HexCombatVerify_' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    Push-Location $repository
    try {
        $assembly = Join-Path $scratch 'HexCombatVerify.dll'
        $response = Join-Path $scratch 'compile.rsp'
        $runtimeConfig = Join-Path $scratch 'HexCombatVerify.runtimeconfig.json'
        $sourcePaths = @('Tools/verify_combat.cs', 'Assets/A_Code/HexCoordinates.cs')
        $modules = @(
            'Combatant', 'CombatTypes', 'CombatMath', 'MovementPoints', 'StatusSet',
            'TurnManager', 'MoveValidator', 'AbilityCatalog', 'AbilityPlan', 'AbilityCaster',
            'AbilityCaster.Effects', 'AbilityCaster.Traps', 'AbilityCaster.Reactions',
            'ActionResolution', 'Dice', 'CombatLog', 'Effects/EffectTypeDefinition',
            'Effects/EffectFamilyDefinition', 'Effects/StatusEffectDefinition', 'Effects/EffectLibrary'
        )
        $sourcePaths += $modules | ForEach-Object { "Assets/A_Code/Combat/$_.cs" }
        $arguments = @('-nologo', '-target:exe', '-langversion:9.0', ('-out:"' + $assembly + '"'))
        $arguments += Get-ChildItem -LiteralPath $references -Filter '*.dll' | ForEach-Object { '-r:"' + $_.FullName + '"' }
        $arguments += $sourcePaths | ForEach-Object { '"' + (Resolve-Path -LiteralPath $_).Path + '"' }
        [IO.File]::WriteAllLines($response, [string[]]$arguments, [Text.UTF8Encoding]::new($false))
        & dotnet $compiler "@$response"
        if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar el núcleo de comprobación.' }
        [IO.File]::WriteAllText($runtimeConfig, '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}')
        & dotnet $assembly
        if ($LASTEXITCODE -ne 0) { throw 'Falló una comprobación del combate.' }
    } finally {
        Pop-Location
    }
} finally {
    foreach ($name in @('HexCombatVerify.dll', 'HexCombatVerify.runtimeconfig.json', 'compile.rsp')) {
        $file = Join-Path $scratch $name
        if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file -Force }
    }
    Remove-Item -LiteralPath $scratch -Force
}
