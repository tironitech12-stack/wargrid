param([string]$BuildRoot='D:/WargridDev/BuildUnity',[int]$TimeoutSeconds=180)
$ErrorActionPreference='Stop'
$exe=(Resolve-Path (Join-Path $BuildRoot 'Windows/Wargrid.exe')).Path
$assembly=Get-Item (Join-Path $BuildRoot 'Windows/Wargrid_Data/Managed/Assembly-CSharp.dll')
$newer=Get-ChildItem "$PSScriptRoot/../Unity/Assets/Wargrid" -File -Recurse -Include *.cs,*.unity |
    Where-Object LastWriteTimeUtc -gt $assembly.LastWriteTimeUtc
if($newer){throw "Build anterior a $($newer[0].Name). Compile Windows antes do teste."}
$dest=New-Item -ItemType Directory -Path (Join-Path $BuildRoot ("QA-"+(Get-Date -Format yyyyMMdd-HHmmss-fff)))
$log=Join-Path $dest.FullName 'runtime.log'
Write-Output $dest.FullName
$previous=$env:WARGRID_BUILD
try {
    $env:WARGRID_BUILD=$dest.FullName
    $player=Start-Process -FilePath $exe -WindowStyle Hidden -PassThru -ArgumentList "-wargridCheck -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile `"$log`""
    if(!$player.WaitForExit($TimeoutSeconds*1000)){
        $player.Kill()
        throw "Tempo de teste excedido. Consulte $log"
    }
    $report=Get-Content $log -Raw
    Select-String -Path $log -Pattern '^PASS |^\w*Exception:|^Error:' | ForEach-Object Line
    if($player.ExitCode -ne 0 -or $report -match '(?m)^\w*Exception:'){throw "Falha no player. Consulte $log"}
    Add-Type -AssemblyName System.Drawing
    foreach($mark in 'PASS 16x16','PASS grenades','PASS spectator + elimination','PASS first to 10','PASS career preview and XP','PASS revive and temporary cover','PASS casual 4x4 75s','PASS HUD 2/3/4 both hands','PASS WARGRID RUNTIME'){
        if(!$report.Contains($mark)){throw "Resultado ausente em $log ($mark)"}
    }
    Add-Type -AssemblyName System.Drawing
    foreach($shot in 'menu','career','campo','squad','smoke','spectator'){
        $file=Get-Item (Join-Path $dest.FullName "$shot.png")
        $bitmap=[System.Drawing.Bitmap]::new($file.FullName)
        try {
            $first=$bitmap.GetPixel(0,0).ToArgb()
            $different=0
            for($y=0;$y -lt $bitmap.Height;$y+=32){
                for($x=0;$x -lt $bitmap.Width;$x+=32){
                    if($bitmap.GetPixel($x,$y).ToArgb() -ne $first){$different++}
                }
            }
            if($different -lt 10){throw "Captura sem imagem ($shot)"}
        } finally {$bitmap.Dispose()}
    }
} finally {
    $env:WARGRID_BUILD=$previous
}
