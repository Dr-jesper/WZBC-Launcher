[CmdletBinding()]
param([Parameter(Mandatory)][string]$PublishDirectory,[Parameter(Mandatory)][string]$OutputDirectory,
    [Parameter(Mandatory)][string]$Version,[Parameter(Mandatory)][string]$ArchiveStem,
    [string]$SigningIdentity=$env:WZBC_MACOS_SIGNING_IDENTITY,
    [string]$SigningKeychain=$env:WZBC_MACOS_SIGNING_KEYCHAIN,
    [switch]$AllowAdHocSigning)
$ErrorActionPreference='Stop'
if (-not $IsMacOS) { throw 'Local Mac packaging/signature inspection requires macOS.' }
. (Join-Path $PSScriptRoot '../conduit/Build-Shared.ps1')
Assert-ConduitHeavyGate
. (Join-Path $PSScriptRoot 'Signing.ps1')
$signing=Resolve-ShouMacSigning -Identity $SigningIdentity -Keychain $SigningKeychain -AllowAdHoc:$AllowAdHocSigning
$signArgs=$signing.arguments
$previousKeychains=@(Get-ShouMacKeychainSearchList)
try {
if ($signing.identity -ne '-') {
    # codesign also resolves the private key through the search list, even with
    # --keychain. Restore that list on both success and failure.
    Set-ShouMacKeychainSearchList (@($signing.keychain)+@($previousKeychains | Where-Object { $_ -ne $signing.keychain }))
}
$publish=Assert-ConduitTaskPath $PublishDirectory
$output=Assert-ConduitTaskPath $OutputDirectory
$app=Join-Path $output 'WZBC-Launcher.app'
$mac=Join-Path $app 'Contents/MacOS'
$res=Join-Path $app 'Contents/Resources'
$helpers=Join-Path $app 'Contents/Helpers'
$null=New-Item -ItemType Directory -Path (Split-Path $mac),$res,$helpers -Force
Copy-Item -LiteralPath $publish -Destination $mac -Recurse
# Resource directories do not belong in the code directory: codesign treats dotted
# package/version directories there as nested bundles instead of ordinary resources.
foreach ($name in @('licenses','LICENSE','LICENCE','THIRD-PARTY-METADATA.json')) {
    $source=Join-Path $mac $name
    if (Test-Path -LiteralPath $source) { Move-Item -LiteralPath $source -Destination (Join-Path $res $name) }
}
$repo=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$brokerRoot=Join-Path $repo 'src/SHOU.Launcher.Desktop/Native/MacOS'
$brokerManifest=Get-Content -Raw -LiteralPath (Join-Path $brokerRoot 'frozen-arm64-v1/manifest.json') | ConvertFrom-Json
$brokerSource=Join-Path $brokerRoot 'credential_broker.c'
$brokerPayload=Join-Path $brokerRoot 'frozen-arm64-v1/SHOU.CredentialBroker'
$broker=Join-Path $helpers 'SHOU.CredentialBroker'
$brokerIncluded=$signing.identity -ne '-'
if ($brokerIncluded) {
    # A fixed-identity package must ship a broker rebuilt for this app identifier
    # and signed by the same certificate; otherwise Keychain isolation is broken.
    if ($brokerManifest.identifier -ne 'cn.wzbcmc.launcher.credentials.v1' -or
        (Get-FileHash $brokerSource -Algorithm SHA256).Hash.ToLowerInvariant() -ne $brokerManifest.source_sha256 -or
        (Get-FileHash $brokerPayload -Algorithm SHA256).Hash.ToLowerInvariant() -ne $brokerManifest.payload_sha256) {
        throw 'Frozen credential component does not match the WZBC source/identifier. Rebuild it with scripts/macos/build_credential_broker.py before a signed package.'
    }
    if ($brokerManifest.signing_identity -ne $signing.identity) {
        throw 'Fixed credential component signer differs from the launcher signer. Rebuild/sign the component explicitly for an intentional signing-identity migration.'
    }
    Copy-Item -LiteralPath $brokerPayload -Destination $broker
    & /bin/chmod +x $broker
    if ($LASTEXITCODE -ne 0) { throw 'Cannot set credential component executable permission.' }
    # Preserve the entire reviewed signed executable. Re-signing or recompiling it
    # with a different host SDK can change the cdhash and prompt again after updates.
    & /usr/bin/codesign --verify --strict $broker
    if ($LASTEXITCODE -ne 0) { throw 'Credential component signature verification failed.' }
}
# Ad-hoc packages have no certificate, so MacCredentialBrokerClient never starts the
# broker and keeps the local credential store; shipping the helper would be dead weight.
# Same rounded #5F1885 tile as the Windows club.ico (scripts/conduit/New-ClubIcon.ps1 -MacIconPng).
Copy-Item -LiteralPath (Join-Path $repo 'src/SHOU.Launcher.Desktop/Assets/Conduit/app-icon.png') -Destination (Join-Path $res 'club-logo.png')
Copy-Item -LiteralPath (Join-Path $repo 'LICENSE'),(Join-Path $repo 'Plain Craft Launcher 2/LICENCE') -Destination $res
$iconset=Join-Path $env:TMPDIR ('wzbc-'+[guid]::NewGuid().ToString('N')+'.iconset')
$null=New-Item -ItemType Directory -Path $iconset
foreach ($size in @(16,32,128,256,512)) {
    foreach ($scale in @(1,2)) {
        $name="icon_$($size)x$($size)"+$(if ($scale -eq 2) {'@2x'} else {''})+'.png'
        & /usr/bin/sips -z ($size*$scale) ($size*$scale) (Join-Path $res 'club-logo.png') --out (Join-Path $iconset $name) | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'Cannot generate bundle icon.' }
    }
}
& /usr/bin/iconutil -c icns $iconset -o (Join-Path $res 'WZBC.icns')
if ($LASTEXITCODE -ne 0) { throw 'Cannot encode bundle icon.' }
@"
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleExecutable</key><string>SHOU.Launcher.Desktop</string>
<key>CFBundleIdentifier</key><string>cn.wzbcmc.launcher</string>
<key>CFBundleName</key><string>WZBC-Launcher</string>
<key>CFBundleDisplayName</key><string>潮涌核心社启动器</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleIconFile</key><string>WZBC.icns</string>
<key>CFBundleVersion</key><string>$Version</string>
<key>CFBundleShortVersionString</key><string>$Version</string>
<key>NSHighResolutionCapable</key><true/>
<key>LSMinimumSystemVersion</key><string>14.0</string>
</dict></plist>
"@ | Set-Content -LiteralPath (Join-Path $app 'Contents/Info.plist') -Encoding utf8
& /bin/chmod +x (Join-Path $mac 'SHOU.Launcher.Desktop')
if ($LASTEXITCODE -ne 0) { throw 'Cannot set apphost executable permission.' }
$buildInfoPath=Join-Path $mac 'BUILD-INFO.json'
if (Test-Path -LiteralPath $buildInfoPath) {
    $buildInfo=Get-Content -Raw -LiteralPath $buildInfoPath | ConvertFrom-Json -AsHashtable
    $buildInfo.signing=$signing.mode
    $buildInfo.signing_identity=$signing.identity
    $buildInfo.packaging_script_sha256=(Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($brokerIncluded) {
        $buildInfo.credential_broker=@{protocol=1;identifier=$brokerManifest.identifier;frozen_source_sha256=$brokerManifest.source_sha256;frozen_payload_sha256=$brokerManifest.payload_sha256}
        $buildInfo.credential_broker.signing_identity=$brokerManifest.signing_identity
        $buildInfo.credential_broker.cdhash=$brokerManifest.cdhash
    } else {
        $buildInfo.credential_broker=@{protocol=1;included=$false;reason='ad-hoc package uses the local credential store'}
    }
    $buildInfo | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $buildInfoPath -Encoding utf8
    $buildInfo | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $output 'BUILD-INFO.json') -Encoding utf8
}
$nativeReport=@()
foreach ($file in Get-ChildItem -LiteralPath $mac -File -Recurse) {
    $kind = & /usr/bin/file -b $file.FullName
    if ($kind -match 'Mach-O') {
        $arch = & /usr/bin/lipo -archs $file.FullName
        if ($LASTEXITCODE -ne 0 -or $arch -notmatch 'arm64') { throw "Native dependency is not arm64: $($file.Name)" }
        $links = & /usr/bin/otool -L $file.FullName
        $dependencyRows = @($links | Where-Object { $_ -match '^\s+' })
        if ($LASTEXITCODE -ne 0 -or ($dependencyRows -join "`n") -match '/opt/homebrew|/Users/[^/]+/') { throw "Unexpected developer-machine native dependency: $($file.Name)" }
        $nativeReport += @{file=$file.Name;architectures=$arch;dependencies=$dependencyRows;signature=$signing.mode}
    }
    # All files in Contents/MacOS are code subcomponents, including PE DLLs and JSON data.
    # Follow Avalonia's explicit per-file signing order, then sign the apphost/bundle last.
    # codesign stores generic-file signatures in xattrs; ditto preserves them in the archive.
    if ($file.Name -eq 'SHOU.Launcher.Desktop') { continue }
    # Runtime-pack binaries arrive with Microsoft's timestamped signature; replacing it in place can
    # fail with "timestamps differ" on hosted runners. Strip it first (no-op for unsigned files).
    if ($kind -match 'Mach-O') { & /usr/bin/codesign --remove-signature $file.FullName 2>&1 | Out-Null }
    $signed=$false
    foreach ($attempt in 1..2) {
        & /usr/bin/codesign --force --sign $signing.identity @signArgs $file.FullName 2>&1 | Out-Host
        if ($LASTEXITCODE -eq 0) { $signed=$true; break }
        Start-Sleep -Seconds 2
    }
    if (-not $signed) { throw "Local native signing failed: $($file.Name)" }
    & /usr/bin/codesign --verify --strict $file.FullName
    if ($LASTEXITCODE -ne 0) { throw "Individual signature verification failed: $($file.Name)" }
}
$requirementArgs=@()
if ($signing.identity -ne '-') {
    # Pin the certificate and app identifier, never a per-build executable hash.
    # Reusing the exported identity on CI produces the same designated requirement.
    $requirement='designated => identifier "cn.wzbcmc.launcher" and certificate leaf = H"'+$signing.identity+'"'
    $requirementArgs=@('--requirements',('='+$requirement))
}
& /usr/bin/codesign --force --sign $signing.identity @signArgs @requirementArgs --identifier cn.wzbcmc.launcher --entitlements (Join-Path $PSScriptRoot 'Entitlements.plist') $app 2>&1 | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Local bundle signing failed.' }
& /usr/bin/codesign --verify --strict $app
if ($LASTEXITCODE -ne 0) { throw 'Local bundle signature verification failed.' }
$requirementText=(& /usr/bin/codesign -d -r- $app 2>&1) -join "`n"
if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect bundle designated requirement.' }
if ($signing.identity -ne '-' -and ($requirementText -match 'designated => cdhash' -or $requirementText -notmatch $signing.identity)) { throw 'Bundle does not retain the fixed certificate requirement.' }
@{mode=$signing.mode;identity=$signing.identity;notarized=$false;designated_requirement=$requirementText} |
    ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $output 'SIGNING-INFO.json')
if ($brokerIncluded) {
    $brokerSignature=(& /usr/bin/codesign -d -r- --verbose=4 $broker 2>&1) -join "`n"
    if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect credential component identity.' }
    @{protocol=1;included=$true;identity=$brokerManifest.signing_identity;launcher_identity=$signing.identity;frozen_source_sha256=$brokerManifest.source_sha256;frozen_payload_sha256=$brokerManifest.payload_sha256;signature=$brokerSignature} |
        ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $output 'CREDENTIAL-BROKER-INFO.json')
} else {
    @{protocol=1;included=$false;identity='-';launcher_identity=$signing.identity;reason='ad-hoc package uses the local credential store'} |
        ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $output 'CREDENTIAL-BROKER-INFO.json')
}
$nativeReport | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $output 'native-dependencies.json')
& /usr/bin/ditto -c -k --sequesterRsrc --keepParent $app (Join-Path $output ($ArchiveStem+'.zip'))
if ($LASTEXITCODE -ne 0) { throw 'Bundle archive failed.' }
} finally {
    Set-ShouMacKeychainSearchList $previousKeychains
    if ($iconset -and (Test-Path -LiteralPath $iconset)) { Remove-Item -LiteralPath $iconset -Recurse -Force }
}
