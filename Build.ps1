param([Parameter(Mandatory=$true)][string]$SPT)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path $SPT).Path
Set-Location $PSScriptRoot
if (-not (Test-Path "$root/BepInEx/core/0Harmony.dll") -or -not (Test-Path "$root/EscapeFromTarkov_Data/Managed/UnityEngine.CoreModule.dll")) {
    throw 'Set -SPT to the root of your SPT 4.1.x installation.'
}
New-Item -ItemType Directory -Force -Path refs | Out-Null
if (-not (Test-Path refs/hollowed-4.1.0.dll)) {
    Invoke-WebRequest -UseBasicParsing -Uri 'https://raw.githubusercontent.com/SP-Tushonka/modules/4.1.0/project/Shared/Hollowed/hollowed.dll' -OutFile refs/hollowed-4.1.0.dll
}
if ((Get-FileHash refs/hollowed-4.1.0.dll -Algorithm SHA256).Hash -ne 'E40F6E470CD3C09E827900EFE98BB490920E97CAE962880DCA23DDF2A78E501C') {
    throw 'SPT reference version mismatch'
}
dotnet build Server/Nocturne.Server.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw 'Server build failed' }
dotnet build Client/Nocturne.csproj -c Release "-p:SPT=$root"
if ($LASTEXITCODE -ne 0) { throw 'Client build failed' }
$plugin = 'release/BepInEx/plugins/Nocturne'
$server = 'release/SPT_Runtime/user/mods/Nocturne'
New-Item -ItemType Directory -Force -Path $plugin,$server | Out-Null
Copy-Item 'Client/bin/Release/netstandard2.1/Nocturne.dll' $plugin -Force
Copy-Item 'Server/bin/Release/net10.0/Nocturne.Server.dll' $server -Force
New-Item -ItemType Directory -Force -Path "$plugin/Assets" | Out-Null
Copy-Item 'Assets/black-clearance.png','Assets/noc-sweep.wav','Assets/NOC.png','Assets/noc-alert.wav','Assets/noc-pa.wav','Assets/nocturne.geo','Assets/noc-albedo.tga','Assets/noc-normal.tga','Assets/noc-finish.tga' "$plugin/Assets/" -Force
Get-ChildItem 'Assets' -Filter 'noc-sweep-?.wav' | Copy-Item -Destination "$plugin/Assets/" -Force
Copy-Item 'NOCTURNE-RU.md','README-EN.md','README-RU.md','WEAVE-MESHES.md','HF1-RU.md' 'release/' -Force
dotnet run -c Release --project Tests/Tests.csproj
if ($LASTEXITCODE -ne 0) { throw 'Validation failed' }
dotnet run -c Release --project ReceiverTests/ReceiverTests.csproj
if ($LASTEXITCODE -ne 0) { throw 'Q4 receiver validation failed' }
dotnet run -c Release --project BenchTests/BenchTests.csproj
if ($LASTEXITCODE -ne 0) { throw "Twisted Weapmod validation failed" }
dotnet run -c Release --project NativeTests/NativeTests.csproj
if ($LASTEXITCODE -ne 0) { throw 'Native workshop validation failed' }
dotnet run -c Release --project MenuTests/MenuTests.csproj
if ($LASTEXITCODE -ne 0) { throw 'Menu validation failed' }
dotnet run -c Release --project IconTests/IconTests.csproj -- Assets
if ($LASTEXITCODE -ne 0) { throw 'Inventory validation failed' }
dotnet run -c Release --project OutfitTests/OutfitTests.csproj -- Assets
if ($LASTEXITCODE -ne 0) { throw 'Outfit validation failed' }
dotnet run -c Release --project RaidTests/RaidTests.csproj
if ($LASTEXITCODE -ne 0) { throw 'Raid lifecycle validation failed' }
dotnet run -c Release --project Recovery/Recovery.csproj -- --self-test
if ($LASTEXITCODE -ne 0) { throw 'Profile tool validation failed' }
$tools = 'release/Tools/Nocturne'
New-Item -ItemType Directory -Force -Path $tools | Out-Null
Copy-Item 'Recovery/bin/Release/net10.0/Nocturne.Profile.dll','Recovery/bin/Release/net10.0/Nocturne.Profile.runtimeconfig.json','Recovery/bin/Release/net10.0/Nocturne.Profile.deps.json','Recovery/verify.cmd','Recovery/check.cmd','Recovery/copy.cmd','Recovery/Nocturne-1.0.0-Report.html' $tools -Force
$pluginPath = "BepInEx/plugins/Nocturne"
$names = @("$pluginPath/Nocturne.dll", "SPT_Runtime/user/mods/Nocturne/Nocturne.Server.dll")
foreach ($asset in @('nocturne.geo','noc-albedo.tga','noc-normal.tga','noc-finish.tga','NOC.png','black-clearance.png','noc-pa.wav','noc-alert.wav','noc-sweep.wav')) {
    $names += "$pluginPath/Assets/$asset"
}
$manifest = foreach ($relative in $names) {
    $digest = (Get-FileHash -LiteralPath (Join-Path 'release' $relative) -Algorithm SHA256).Hash
    "$digest  $relative"
}
Set-Content -LiteralPath "$tools/runtime.sha256" -Value $manifest -Encoding ASCII
dotnet "$tools/Nocturne.Profile.dll" --verify release
if ($LASTEXITCODE -ne 0) { throw 'Release verification failed' }
Write-Output 'Built release/. Your SPT installation was not modified.'
