param(
    [string]$Editor='D:/WargridDev/UnityEditor/Editor/Unity.exe',
    [string]$Fly='flyctl',
    [switch]$Publish
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$previous=$env:WARGRID_BUILD
try {
    $env:WARGRID_BUILD="$root/Unity/Builds"
    $context="$env:WARGRID_BUILD/Dedicated"
    $log="$root/Unity/Logs/WargridLinux.log"
    if (!(Test-Path "$(Split-Path $Editor)/Data/PlaybackEngines/LinuxStandaloneSupport")) {
        throw 'Instale Linux Build Support (Mono) para a versão do Unity do projeto.'
    }
    New-Item -ItemType Directory -Force -Path "$root/Unity/Logs",$context | Out-Null
    $env:WARGRID_BUILD=$context
    $p=Start-Process $Editor -WindowStyle Hidden -Wait -PassThru -ArgumentList @(
        '-batchmode','-nographics','-quit','-projectPath',"`"$root/Unity`"",
        '-buildTarget','Linux64','-executeMethod','WargridBuild.Linux','-logFile',"`"$log`""
    )
    if ($p.ExitCode -ne 0 -or !(Test-Path "$context/Linux/Wargrid.x86_64")) {
        throw "Falha ao compilar o servidor. Consulte $log"
    }
    Copy-Item "$PSScriptRoot/Dockerfile.dedicated" "$context/Dockerfile" -Force
    Copy-Item "$PSScriptRoot/online/package*.json","$PSScriptRoot/online/server.js","$PSScriptRoot/online/accounts.js","$PSScriptRoot/online/load.test.js","$PSScriptRoot/wargrid.conf","$PSScriptRoot/web.tar.gz","$root/fly.toml" $context -Force
    Set-Content "$context/.dockerignore" -Encoding ascii -Value @(
        '**','!Dockerfile','!Linux/','!Linux/**','Linux/*BackUpThisFolder*/','Linux/*DoNotShip*/',
        '!package*.json','!server.js','!accounts.js','!load.test.js','!wargrid.conf','!web.tar.gz'
    )
    Write-Output "Pacote dedicado em $context"
    if ($Publish) {
        & $Fly deploy $context --config "$context/fly.toml" --remote-only --ha=false --vm-memory 2048
        if ($LASTEXITCODE) { throw 'Falha ao publicar o servidor dedicado.' }
    }
} finally {
    $env:WARGRID_BUILD=$previous
}
