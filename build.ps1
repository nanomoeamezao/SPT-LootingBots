param(
    [Parameter(Mandatory)][string]$GameDir,
    [string]$BigBrainPath = "$GameDir\BepInEx\plugins\DrakiaXYZ-BigBrain.dll"
)

$ErrorActionPreference = 'Stop'
$game = (Resolve-Path -LiteralPath $GameDir).Path
$server = "$game\SPT_Runtime"
$bigBrain = (Resolve-Path -LiteralPath $BigBrainPath).Path
$dotnet = (Get-Command dotnet.exe).Source

if ((Get-Item -LiteralPath "$game\EscapeFromTarkov.exe").VersionInfo.FilePrivatePart -ne 48982) {
    throw 'Expected EFT build 48982'
}
if ([Reflection.AssemblyName]::GetAssemblyName("$server\SPTarkov.Server.Core.dll").Version -ne [version]'5.0.0.0') {
    throw 'Expected SPT 5.0.0'
}
if ([Reflection.AssemblyName]::GetAssemblyName($bigBrain).Version -ne [version]'2.0.0.0') {
    throw 'Expected BigBrain 2.0.0'
}

$homeDir = "$PSScriptRoot\.tools\home"
New-Item -ItemType Directory -Force -Path "$homeDir\temp" | Out-Null
$buildEnvironment = @{
    DOTNET_CLI_HOME = $homeDir
    DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
    DOTNET_NOLOGO = '1'
    NUGET_PACKAGES = "$homeDir\packages"
    NUGET_HTTP_CACHE_PATH = "$homeDir\http-cache"
    NUGET_PLUGINS_CACHE_PATH = "$homeDir\plugins-cache"
    NUGET_SCRATCH = "$homeDir\scratch"
    MSBUILDUSEREXTENSIONSPATH = "$homeDir\msbuild"
    APPDATA = "$homeDir\Roaming"
    LOCALAPPDATA = "$homeDir\Local"
    TEMP = "$homeDir\temp"
    TMP = "$homeDir\temp"
}
$previous = @{}
$stage = "$PSScriptRoot\stage"
$client = "$stage\BepInEx\plugins\Skwizzy.LootingBots"
$backend = "$stage\SPT_Runtime\user\mods\Skwizzy.LootingBots"
try {
    foreach ($key in $buildEnvironment.Keys) {
        $previous[$key] = [Environment]::GetEnvironmentVariable($key)
        [Environment]::SetEnvironmentVariable($key, $buildEnvironment[$key])
    }

    $common = @('-c', 'Release', '--disable-build-servers', '--source', $homeDir)
    & $dotnet build "$PSScriptRoot\LootingBots\LootingBots.csproj" @common "-p:SptGameDir=$game" "-p:BigBrainPath=$bigBrain" '-p:FikaCorePath=' "-p:ReleaseOutputDir=$client/"
    if ($LASTEXITCODE) { throw 'Looting Bots client build failed' }
    & $dotnet build "$PSScriptRoot\LootingBots.Server\LootingBots.Server.csproj" @common "-p:SptServerRuntime=$server" "-p:ReleaseOutputDir=$backend/"
    if ($LASTEXITCODE) { throw 'Looting Bots server build failed' }
} finally {
    foreach ($key in $previous.Keys) {
        [Environment]::SetEnvironmentVariable($key, $previous[$key])
    }
}

$clientDll = "$client\Skwizzy.LootingBots.dll"
$serverDll = "$backend\Skwizzy.LootingBots.dll"
Get-Item -LiteralPath "$client\LICENSE", "$backend\LICENSE", "$backend\Config\config.json" | Out-Null
$hashes = Get-FileHash -LiteralPath $clientDll, $serverDll
if ($hashes[0].Hash -eq $hashes[1].Hash) { throw 'Client and server DLLs must differ' }
$hashes | ForEach-Object { "$($_.Hash)  $([IO.Path]::GetRelativePath($PSScriptRoot, $_.Path))" }
