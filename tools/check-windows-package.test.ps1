#Requires -Version 7.4
param([switch]$CheckBuildGate)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$tool = Join-Path $PSScriptRoot 'check-windows-package.ps1'
$folder = [IO.Directory]::CreateTempSubdirectory('sub terra manifest ')
$mono = 'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll'
$il2cpp = 'GameAssembly.dll'

function Test-ManifestContract($Data) {
    # Compare only the flat serializable fields. This does not run Unity serialization.
    $gate = Join-Path $PSScriptRoot '../sub-terra/Assets/_Project/Editor/DataValidation/PhasePWindowsBuildGate.cs'
    $source = Get-Content -LiteralPath $gate -Raw
    $body = [regex]::Match($source, '\bclass\s+BuildManifest\s*\{([^{}]*)\}').Groups[1].Value
    $fields = [regex]::Matches($body, '\bpublic\s+(\w+)\s+(\w+)\s*;')
    if ($fields.Count -ne $Data.Count) {
        throw "BuildManifest has $($fields.Count) fields, fixture has $($Data.Count). Review the package contract."
    }
    foreach ($field in $fields) {
        $name = $field.Groups[2].Value
        $type = switch ($name) {
            'saveVersion' { 'int' }
            'totalSizeBytes' { 'ulong' }
            default { 'string' }
        }
        if ($name -cnotin $Data.Keys -or $field.Groups[1].Value -cne $type) {
            throw "Unexpected BuildManifest field: $($field.Value)"
        }
    }
    Write-Output "OK BuildManifest ($($fields.Count) fields)"
}

function New-Fixture([string]$Case) {
    $data = [ordered]@{
        productName = 'sub-terra'; gameVersion = '1.0'; saveVersion = 5
        buildChannel = 'Qa'; buildId = '20260922-070019'; target = 'Windows x64'
        totalSizeBytes = 1024; unityVersion = '6000.5.4f1'; unityRevision = 'd550df8bd089'
        scriptingBackend = 'Mono'; gitCommit = ('a' * 40); gitWorktreeState = 'clean'
    }
    if ($CheckBuildGate -and $Case -eq 'mono') { Test-ManifestContract $data }
    $files = @('README.txt','CHANGELOG.txt','UnityPlayer.dll','sub-terra.exe')
    $markers = @($mono)
    switch ($Case) {
        'il2cpp' { $data.buildChannel = 'Release'; $data.scriptingBackend = 'IL2CPP'; $markers = @($il2cpp) }
        'legacy' { $data.Remove('unityRevision'); $data.Remove('gitCommit') }
        'missing' { $data.Remove('gameVersion') }
        'dirty' { $data.gitWorktreeState = 'dirty' }
        'unknown' { $data.scriptingBackend = 'unknown' }
        'wrong' { $markers = @($il2cpp) }
        'both' { $markers += $il2cpp }
        'neither' { $markers = @() }
        'duplicate' { $files += 'build_manifest.JSON' }
        'unsafe' { $files += '../other' }
        'id' { $data.buildId = '20260922-061404' }
        'channel' { $data.buildChannel = 'Release' }
        'bad-date' { $data.buildId = '20260231-070019' }
        'sha' { $data.gitCommit = 'abcdef' }
        'type' { $data.saveVersion = '5' }
        'bad-zip' { [IO.File]::WriteAllText($zip, 'invalid'); return }
    }
    $json = ConvertTo-Json $data -Compress
    if ($Case -eq 'bad-json') { $json = '{bad}' }
    if ($Case -eq 'duplicate-field') { $json = '{"target":"other",' + $json.Substring(1) }
    $archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($name in ($files + $markers + @('BUILD_MANIFEST.json'))) {
            if ($Case -eq 'no-manifest' -and $name -eq 'BUILD_MANIFEST.json') { continue }
            $writer = [IO.StreamWriter]::new($archive.CreateEntry($name).Open())
            try {
                if ($name -ceq 'BUILD_MANIFEST.json') { $writer.Write($json) }
                elseif ($name -ne $mono -or $Case -ne 'empty') { $writer.Write('fixture') }
            } finally { $writer.Dispose() }
        }
    } finally { $archive.Dispose() }
    if ($Case -notin 'no-hash','partial') {
        $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
        if ($Case -in 'hash','failed-receipt') { $hash = '0' * 64 }
        [IO.File]::WriteAllText("$zip.sha256", $hash)
    }
}

$cases = [ordered]@{
    mono = 'PASS Qa .* Mono'; il2cpp = 'PASS Release .* IL2CPP'
    legacy = 'Missing gitCommit'; missing = 'Missing gameVersion'
    dirty = 'gitWorktreeState is dirty'; unknown = 'scriptingBackend is unknown'
    wrong = 'does not match'; both = 'conflicting'; neither = 'Missing or conflicting'
    duplicate = 'Duplicate ZIP'; unsafe = 'Unsafe ZIP'; id = 'filename'; channel = 'filename'
    'bad-date' = 'timestamp'; sha = 'Invalid gitCommit'; type = 'invalid saveVersion'
    'bad-json' = 'Invalid BUILD_MANIFEST'; 'bad-zip' = 'Invalid ZIP'; 'duplicate-field' = 'Duplicate JSON'
    empty = 'Empty backend DLL'
    'no-manifest' = 'Missing or empty root file'; hash = 'SHA-256 mismatch'
    receipt = '^PASS'; 'failed-receipt' = 'SHA-256 mismatch'
    'no-hash' = 'Missing .zip.sha256'; partial = 'PARTIAL'
}
try {
    foreach ($case in $cases.Keys) {
        $channel = if ($case -eq 'il2cpp') { 'Release' } else { 'Qa' }
        $zip = Join-Path $folder.FullName "sub-terra-windows-x64-$channel-20260922-070019.zip"
        New-Fixture $case
        $before = (Get-FileHash -LiteralPath $zip).Hash
        $options = @()
        $expected = 1
        if ($case -in 'mono','il2cpp','receipt') { $expected = 0 }
        if ($case -in 'receipt','failed-receipt','partial') { $options += '-BuildReceipt' }
        if ($case -eq 'partial') { $expected = 2; $options += '-AllowMissingChecksum' }
        $output = & pwsh -NoLogo -NoProfile -NonInteractive -File $tool -Zip $zip @options 2>&1 | Out-String
        if ($LASTEXITCODE -ne $expected -or $output -notmatch $cases[$case]) {
            throw "$case returned $LASTEXITCODE instead of $expected. $output"
        }
        if ($case -eq 'receipt' -and $output.Trim() -cne "PASS Qa 20260922-070019 $($before.ToLowerInvariant())") {
            throw "Unexpected package receipt: $output"
        }
        if ($expected -ne 0 -and $output -match '(?m)^PASS ') { throw "False receipt: $case" }
        if ((Get-FileHash -LiteralPath $zip).Hash -ne $before) { throw "Changed input: $case" }
        Write-Output "OK $case"
        [IO.File]::Delete($zip)
        [IO.File]::Delete("$zip.sha256")
    }
    Write-Output "$($cases.Count) CLI tests passed"
} finally {
    [IO.File]::Delete($zip)
    [IO.File]::Delete("$zip.sha256")
    $folder.Delete()
}
