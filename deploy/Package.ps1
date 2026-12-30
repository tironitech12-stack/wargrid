$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '../Unity/Builds/Web'
$archive = Join-Path $PSScriptRoot 'web.tar.gz'
foreach ($pattern in 'index.html','Build/*.wasm','Build/*.data','Build/*.loader.js','Build/*.framework.js') {
    if (!(Test-Path (Join-Path $root $pattern))) { throw "Exportação incompleta. Falta $pattern" }
}
$files = @('index.html','Build','TemplateData')
$index = Join-Path $root 'index.html'
$html = [IO.File]::ReadAllText($index)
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
