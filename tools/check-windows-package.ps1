#Requires -Version 7.4
param(
    [Parameter(Mandatory, Position=0)][string]$Zip,
    [switch]$AllowMissingChecksum,
    [switch]$BuildReceipt
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Read-PackageManifest([IO.Compression.ZipArchiveEntry]$Entry) {
    if ($Entry.Length -lt 2 -or $Entry.Length -gt 65536) { throw 'Invalid manifest size (limit 64 KiB)' }
    $stream = $Entry.Open()
    try {
        $bytes = [byte[]]::new($Entry.Length)
        $stream.ReadExactly($bytes, 0, $bytes.Length)
        if ($stream.ReadByte() -ne -1) { throw 'Manifest length mismatch' }
    } finally { $stream.Dispose() }

    $json = [Text.UTF8Encoding]::new($false, $true).GetString($bytes).TrimStart([char]0xfeff)
    try {
        $document = [Text.Json.JsonDocument]::Parse($json, [Text.Json.JsonDocumentOptions]::new())
    } catch { throw "Invalid BUILD_MANIFEST.json: $($_.Exception.Message)" }
    try {
        $values = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
        $names = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        foreach ($property in $document.RootElement.EnumerateObject()) {
            if (!$names.Add($property.Name)) { throw "Duplicate JSON field: $($property.Name)" }
            $values.Add($property.Name, $property.Value.Clone())
        }
        return $values
    } finally { $document.Dispose() }
}

function Get-PackageEntries([IO.Compression.ZipArchive]$Archive) {
    $entries = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($entry in $Archive.Entries) {
        $name = $entry.FullName.Replace('\','/')
        if ($name -match '(^/|//|[:\x00-\x1f]|[. ](/|$))') { throw "Unsafe ZIP path: $name" }
        $key = $name.TrimEnd('/')
        if (!$entries.TryAdd($key, $entry)) { throw "Duplicate ZIP path: $key" }
        if ($key -match '/BUILD_MANIFEST\.json$') { throw "Unexpected nested manifest: $key" }
    }
    foreach ($required in 'BUILD_MANIFEST.json','README.txt','CHANGELOG.txt','sub-terra.exe','UnityPlayer.dll') {
        if (!$entries.ContainsKey($required) -or $entries[$required].Length -eq 0) {
            throw "Missing or empty root file: $required"
        }
    }
    return $entries
}

function Test-PackageEvidence($Fields, $Entries, [string]$FileName) {
    $issues = [Collections.Generic.List[string]]::new()
    $patterns = @{
        productName = '\S'
        gameVersion = '\S'
        buildChannel = '^(Development|Qa|Release)$'
        buildId = '^[0-9]{8}-[0-9]{6}$'
        target = '^Windows x64$'
        unityVersion = '^[0-9]+\.[0-9]+\.[0-9]+[abfp][0-9]+$'
        unityRevision = '^[0-9a-fA-F]{12,40}$'
        scriptingBackend = '^(Mono|IL2CPP)$'
        gitCommit = '^([0-9a-fA-F]{40}|[0-9a-fA-F]{64})$'
        gitWorktreeState = '^clean$'
    }
    foreach ($key in $patterns.Keys) {
        if (!$Fields.ContainsKey($key)) { $issues.Add("Missing $key"); continue }
        $field = $Fields[$key]
        if ($field.ValueKind -ne 'String') { $issues.Add("Expected string: $key"); continue }
        $value = $field.GetString()
        if ($value.Trim() -eq 'unknown' -or ($key -eq 'gitWorktreeState' -and $value -eq 'dirty')) { $issues.Add("$key is $value"); continue }
        if ($value -cmatch '[\x00-\x1f]' -or $value -cnotmatch $patterns[$key] -or
            ($key -in 'gitCommit','unityRevision' -and $value -match '^0+$')) {
            $issues.Add("Invalid $key")
        }
    }
    foreach ($key in 'saveVersion','totalSizeBytes') {
        if (!$Fields.ContainsKey($key) -or $Fields[$key].ValueKind -ne 'Number' -or
            $Fields[$key].GetRawText() -notmatch '^[1-9][0-9]*$' -or
            $null -eq ($Fields[$key].GetRawText() -as [uint64]) -or
            ($key -eq 'saveVersion' -and $null -eq ($Fields[$key].GetRawText() -as [int]))) {
            $issues.Add("Missing or invalid $key")
        }
    }
    if ($Fields.ContainsKey('buildId') -and $Fields.ContainsKey('buildChannel')) {
        $id = $Fields['buildId'].ToString()
        $channel = $Fields['buildChannel'].ToString()
        $date = [datetime]::MinValue
        if (![datetime]::TryParseExact($id, 'yyyyMMdd-HHmmss', [cultureinfo]::InvariantCulture,
                [Globalization.DateTimeStyles]::None, [ref]$date)) { $issues.Add('Invalid buildId timestamp') }
        if ([IO.Path]::GetFileName($FileName) -cne "sub-terra-windows-x64-$channel-$id.zip") {
            $issues.Add('ZIP filename disagrees with buildChannel or buildId')
        }
        $folder = [IO.FileInfo]::new($FileName).Directory
        if ($folder.Parent -and $folder.Parent.Parent -and $folder.Parent.Parent.Name -eq 'Windows-x64' -and
            ($folder.Parent.Name -cne $channel -or $folder.Name -cne $id)) {
            $issues.Add('Windows-x64 directory disagrees with buildChannel or buildId')
        }
    }

    $mono = 'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll'
    $il2cpp = 'GameAssembly.dll'
    $markers = @($mono,$il2cpp | Where-Object { $Entries.ContainsKey($_) })
    if ($markers.Count -ne 1) { $issues.Add('Missing or conflicting backend DLL markers') }
    elseif ($Entries[$markers[0]].Length -eq 0) { $issues.Add("Empty backend DLL: $($markers[0])") }
    else {
        $observed = if ($markers[0] -eq $mono) { 'Mono' } else { 'IL2CPP' }
        if ($Fields.ContainsKey('scriptingBackend') -and $Fields['scriptingBackend'].ToString() -cne $observed) {
            $issues.Add("scriptingBackend does not match ZIP marker ($observed)")
        }
    }
    if ($issues.Count) { throw ($issues -join '; ') }
}

try {
    $path = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Zip)
    $file = [IO.File]::OpenRead($path)
    try {
        try {
            $archive = [IO.Compression.ZipArchive]::new($file, [IO.Compression.ZipArchiveMode]::Read, $true)
        } catch { throw "Invalid ZIP: $($_.Exception.Message)" }
        try {
            $entries = Get-PackageEntries $archive
            $fields = Read-PackageManifest $entries['BUILD_MANIFEST.json']
            Test-PackageEvidence $fields $entries $path
        } finally { $archive.Dispose() }

        $sidecar = "$path.sha256"
        $verified = $false
        if ([IO.File]::Exists($sidecar)) {
            if ([IO.FileInfo]::new($sidecar).Length -gt 256) { throw 'Invalid SHA-256 file size' }
            $expected = [IO.File]::ReadAllText($sidecar).Trim()
            if ($expected -notmatch '^[a-fA-F0-9]{64}$') { throw 'Invalid SHA-256 text' }
            $file.Position = 0
            $actual = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($file))
            if ($actual -ne $expected) { throw 'SHA-256 mismatch' }
            $verified = $true
        } elseif (!$AllowMissingChecksum) { throw 'Missing .zip.sha256 file' }
    } finally { $file.Dispose() }

    # The gate accepts only this exact single-line receipt after hashing the opened ZIP.
    if ($BuildReceipt -and $verified) {
        Write-Output "PASS $($fields['buildChannel']) $($fields['buildId']) $($actual.ToLowerInvariant())"
        exit 0
    }

    $result = if ($verified) { 'PASS' } else { 'PARTIAL (SHA-256 missing)' }
    Write-Output "$result $($fields['buildChannel']) $($fields['buildId']) $($fields['scriptingBackend']) Unity $($fields['unityVersion']) ($($fields['unityRevision'])) HEAD $($fields['gitCommit'])"
    if (!$verified) { exit 2 }
    exit 0
} catch {
    [Console]::Error.WriteLine("FAIL: $($_.Exception.Message)")
    exit 1
}
