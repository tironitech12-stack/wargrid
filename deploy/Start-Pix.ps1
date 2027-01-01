$ErrorActionPreference='Stop'
$previous=$env:ASAAS_API_KEY
Push-Location "$PSScriptRoot/online"
try {
    if (!$previous) {
        $secret=Get-Content "$env:LOCALAPPDATA/Wargrid/asaas.dpapi" | ConvertTo-SecureString
        $env:ASAAS_API_KEY=[System.Net.NetworkCredential]::new('', $secret).Password
    }
    node server.js
} finally {
    $env:ASAAS_API_KEY=$previous
    Pop-Location
}
