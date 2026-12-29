param(
    [string]$Editor = 'D:\WargridDev\UnityEditor\Editor\Unity.exe',
    [string]$Fly = 'flyctl',
    [switch]$Publish
)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
$previous = $env:WARGRID_BUILD
try {
    $env:WARGRID_BUILD = "$PWD\Unity\Builds"
    $log = "$PWD\Unity\Logs\WargridWeb.log"
    New-Item -ItemType Directory -Force -Path "$PWD\Unity\Logs" | Out-Null
    $process = Start-Process $Editor -Wait -PassThru -WindowStyle Hidden -ArgumentList @(
        '-batchmode','-nographics','-quit','-projectPath',"`"$PWD\Unity`"",
        '-buildTarget','WebGL','-executeMethod','WargridBuild.Web','-logFile',"`"$log`""
    )
    if ($process.ExitCode -ne 0 -or !(Test-Path Unity/Builds/Web/index.html)) {
        throw "Falha ao exportar. Consulte $log"
    }
    & "$PSScriptRoot/Package.ps1"
    if ($Publish) {
        & $Fly deploy --remote-only --ha=false
        if ($LASTEXITCODE -ne 0) { throw 'Falha no deploy da Fly.io' }
    }
} finally {
    $env:WARGRID_BUILD = $previous
    Pop-Location
}
