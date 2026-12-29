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
$r=[Wargrid.CoreRules]::new()
$p=[Numerics.Vector3]::Zero
if(!$r.Take(0) -or $r.Take(1) -or $r.Dock(0,0,4,$p)){throw 'carrier'}
foreach($i in 0,1){
    if(!$r.Dock(0,0,$i,$p)){throw 'dock'}
    $r.Step(8,$true,$true,-1)
    if($r.progress -ne 0){throw 'contested'}
    $r.Step(20,$true,$false,-1)
    if(!$r.Take(0) -or $r.Allowed(0,$i)){throw 'duplicate'}
}
if(!$r.Dock(0,0,5,$p)){throw 'command'}
$r.Step(30,$true,$false,-1)
if($r.winner -ne 0 -or !$r.ended){throw 'win'}
$r=[Wargrid.CoreRules]::new()
$r.Step(420,$false,$false,-1)
if(!$r.ended -or $r.winner -ne -1){throw 'draw'}
Write-Output 'PASS CORE'

$r=[Wargrid.CoreRules]::new()
$r.CheckTeams(1,0,$true)
$r.CheckTeams(1,1,$false)
if($r.ended){throw 'premature elimination'}
$r.CheckTeams(0,2,$false)
if(!$r.elimination -or $r.winner -ne 1){throw 'red win'}
$r=[Wargrid.CoreRules]::new()
$r.CheckTeams(0,0,$false)
if(!$r.ended -or $r.winner -ne -1){throw 'mutual elimination'}
$r=[Wargrid.CoreRules]::new()
if(!$r.Take(0) -or !$r.Dock(0,0,1,$p)){throw 'setup'}
$r.Step(1,$false,$true,1)
$r.Step(1,$true,$true,1)
$r.Step(1,$false,$true,1)
if($r.carrier -ge 0){throw 'steal reset'}
$r.Step(1,$false,$true,1)
if($r.carrier -ne 1 -or $r.site -ne -1){throw 'steal'}
Write-Output 'PASS elimination + steal'
