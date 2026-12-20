[CmdletBinding()]
param([Parameter(Mandatory)][string]$AssemblyPath)
$ErrorActionPreference = 'Stop'

$assembly = [IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $AssemblyPath).Path)
$checks = [ordered]@{}
foreach ($name in @('MS_CLIENT_ID', 'CURSEFORGE_API_KEY', 'GITHUB_SHA')) {
    $value = [Environment]::GetEnvironmentVariable('PCL_' + $name, 'Process')
    $configured = -not [string]::IsNullOrWhiteSpace($value)
    $embedded = $configured -and ([Text.Encoding]::Unicode.GetString($assembly)).Contains($value)
    if ($configured -and -not $embedded) {
        throw "Configured $name was not found in the compiled client assembly. Rebuild with fresh compiler state."
    }
    $checks[$name + 'Configured'] = $configured
    $checks[$name + 'Embedded'] = $embedded
}
Write-Host "Client credential verification: Microsoft=$($checks.MS_CLIENT_IDEmbedded); CurseForge=$($checks.CURSEFORGE_API_KEYEmbedded); commit=$($checks.GITHUB_SHAEmbedded). Values are not printed."
[pscustomobject]$checks

