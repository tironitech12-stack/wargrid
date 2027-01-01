# Portable logic checks. Only vector storage and Min are substituted outside the Editor.
$ErrorActionPreference='Stop'
$src=Get-Content "$PSScriptRoot/../Unity/Assets/Wargrid/Rules.cs" -Raw
$src=$src.Replace('using UnityEngine;','using System.Numerics;').Replace('Vector3.zero','Vector3.Zero').Replace('Mathf.Min','System.Math.Min')
$src=$src.Replace('Mathf.Max','System.Math.Max').Replace('Mathf.RoundToInt','(int)System.Math.Round')
$src+=Get-Content "$PSScriptRoot/../Unity/Assets/Wargrid/WeaponCatalog.cs" -Raw
Add-Type -TypeDefinition $src
foreach($gun in [Wargrid.Magazine]::Loadout()){
    $stock=$gun.loaded+$gun.reserve
    for($n=0;$n -lt $stock;$n++){
        $t=$n*5
        if($gun.loaded -eq 0 -or $n -eq 3){
            if(!$gun.Reload($t) -or $gun.Fire($t+0.1)){throw "reload"}
            $gun.Tick($t+3)
        }
        if(!$gun.Fire($t+4) -or $gun.Fire($t+4.01)){throw "cadence"}
        if($gun.loaded+$gun.reserve -ne $stock-$n-1){throw "stock"}
    }
    if($gun.Fire(5000) -or $gun.Reload(6000)){throw "infinite"}
    Write-Output "PASS $($gun.name) $stock"
}
$r=[Wargrid.RoundRules]::new()
foreach($i in 1..10){
    $r.Step(1,1,0)
    if($r.score[0] -ne ($i-1)){throw 'countdown'}
    $r.countdown=0
    $r.Step(1,1,0)
    if($r.ended -ne ($i -eq 10)){throw 'first to ten'}
    $r.Next()
}
$r=[Wargrid.RoundRules]::new()
$r.countdown=0
$r.Step(120,2,2)
if($r.winner -ne -1 -or $r.ended){throw 'draw'}
$r.Next()
$r.countdown=0
$r.Step(120,1,2)
if($r.score[1] -ne 1){throw 'timeout'}
Write-Output 'PASS rounds'
$r=[Wargrid.RoundRules]::new()
$r.goal=5
foreach($i in 1..5){
    $r.countdown=0
    $r.Step(1,0,1)
    if($r.ended -ne ($i -eq 5)){throw 'custom goal'}
    $r.Next()
}
Write-Output 'PASS first to five'
