$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '../Unity/Builds/Web'
$archive = Join-Path $PSScriptRoot 'web.tar.gz'
foreach ($pattern in 'index.html','Build/*.wasm','Build/*.data','Build/*.loader.js','Build/*.framework.js') {
    if (!(Test-Path (Join-Path $root $pattern))) { throw "Exportação incompleta. Falta $pattern" }
}
$files = @('index.html','Build','TemplateData')
# Unity 6000.7 JSPI touch callbacks can suspend outside the main loop.
$framework = (Get-ChildItem (Join-Path $root 'Build') -Filter '*.framework.js' | Select-Object -First 1).FullName
$js = [IO.File]::ReadAllText($framework)
$direct = 'if(getWasmTableEntry(callbackfunc)(eventTypeId,touchEvent,userData))e.preventDefault()'
if ($js.Contains('new WebAssembly.Suspending(') -and $js.Contains('var touchEventHandlerFunc=e=>{') -and $js.Contains($direct) -and !$js.Contains('touchEventHandlerFunc.wgTouch')) {
    $wrapped = 'if(typeof WebAssembly.promising==="function"){if(e.target===Module["canvas"]&&e.cancelable)e.preventDefault();(touchEventHandlerFunc.wgTouch ||= WebAssembly.promising(wasmTable.get(callbackfunc)))(eventTypeId,touchEvent,userData)}else ' + $direct
    [IO.File]::WriteAllText($framework,$js.Replace($direct,$wrapped),[Text.UTF8Encoding]::new($false))
}
$index = Join-Path $root 'index.html'
$html = [IO.File]::ReadAllText($index)
$html = $html.Replace('// config.devicePixelRatio = 1;', 'config.devicePixelRatio = Math.min(1.25, window.devicePixelRatio || 1);')
if (!$html.Contains('wargrid-browser.js')) {
    if (!$html.Contains('</head>')) { throw 'Modelo HTML inesperado' }
    $html = $html.Replace('</head>', '<script defer src="wargrid-browser.js"></script></head>')
    [IO.File]::WriteAllText($index,$html)
}
Copy-Item "$PSScriptRoot/wargrid-browser.js" $root -Force
$files += 'wargrid-browser.js'
if (!$html.Contains('lobby.js')) {
    $html = $html.Replace('</head>', '<link rel="stylesheet" href="lobby.css"><script defer src="lobby.js"></script></head>')
    [IO.File]::WriteAllText($index,$html)
}
Copy-Item "$PSScriptRoot/lobby.js","$PSScriptRoot/lobby.css" $root -Force
$files += 'lobby.js','lobby.css'
if (Test-Path "$root/StreamingAssets") { $files += 'StreamingAssets' }
tar.exe -czf "$archive.tmp" -C $root @files
if ($LASTEXITCODE -ne 0) { throw 'Falha ao empacotar a exportação Web' }
Move-Item -LiteralPath "$archive.tmp" -Destination $archive -Force
