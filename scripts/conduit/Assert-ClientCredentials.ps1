[CmdletBinding()]
param([Parameter(Mandatory)][string]$AssemblyPath)
$ErrorActionPreference = 'Stop'

$assembly = [IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $AssemblyPath).Path)
function Test-ByteSequence([byte[]]$Bytes, [byte[]]$Needle) {
    if ($Needle.Length -eq 0 -or $Needle.Length -gt $Bytes.Length) { return $false }
    for ($i = 0; $i -le $Bytes.Length - $Needle.Length; $i++) {
        $match = $true
        for ($j = 0; $j -lt $Needle.Length; $j++) { if ($Bytes[$i + $j] -ne $Needle[$j]) { $match = $false; break } }
        if ($match) { return $true }
    }
    return $false
}
$checks = [ordered]@{}
foreach ($name in @('MS_CLIENT_ID', 'CURSEFORGE_API_KEY', 'GITHUB_SHA')) {
    $value = [Environment]::GetEnvironmentVariable('PCL_' + $name, 'Process')
    $configured = -not [string]::IsNullOrWhiteSpace($value)
    $embedded = $configured -and (Test-ByteSequence $assembly ([Text.Encoding]::Unicode.GetBytes($value)) -or Test-ByteSequence $assembly ([Text.Encoding]::UTF8.GetBytes($value)))
    if ($configured -and -not $embedded) {
        throw "Configured $name was not found in the compiled client assembly. Rebuild with fresh compiler state."
    }
    $checks[$name + 'Configured'] = $configured
    $checks[$name + 'Embedded'] = $embedded
}
Write-Host "Client credential verification: Microsoft=$($checks.MS_CLIENT_IDEmbedded); CurseForge=$($checks.CURSEFORGE_API_KEYEmbedded); commit=$($checks.GITHUB_SHAEmbedded). Values are not printed."
[pscustomobject]$checks

