[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$GameDir,
    [string]$Compiler = 'csc.exe',
    [string]$BepInExArchive
)

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'build.ps1') -GameDir $GameDir -Compiler $Compiler
$dll = Join-Path $PSScriptRoot 'bin/SP2MultiplayerTranslator.dll'
$source = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'src/Translator.cs')
if ($source -notmatch '\[BepInPlugin\(Id,\s*"SP2 Multiplayer Translator",\s*"(\d+\.\d+\.\d+)"\)\]') {
    throw 'Cannot read the plugin version from its BepInPlugin attribute.'
}
$version = $Matches[1]

$runtimeVersion = '5.4.23.5'
$runtimeName = "BepInEx_win_x64_${runtimeVersion}.zip"
$runtimeHash = '82f9878551030f54657792c0740d9d51a09500eeae1fba21106b0c441e6732c4'
if (-not $BepInExArchive) {
    $cache = Join-Path $PSScriptRoot '.cache'
    New-Item -ItemType Directory -Path $cache -Force | Out-Null
    $BepInExArchive = Join-Path $cache $runtimeName
    if (-not (Test-Path -LiteralPath $BepInExArchive -PathType Leaf)) {
        $url = "https://github.com/BepInEx/BepInEx/releases/download/v$runtimeVersion/$runtimeName"
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $BepInExArchive
    }
}
if ((Get-FileHash -LiteralPath $BepInExArchive).Hash -ne $runtimeHash) {
    throw 'BepInEx archive SHA-256 does not match the pinned upstream release.'
}

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archiveName = "SP2-Auto-Translation-v$version-win-x64.zip"
$release = Join-Path $PSScriptRoot 'release'
New-Item -ItemType Directory -Path $release -Force | Out-Null
$archivePath = Join-Path $release $archiveName
$staged = "$archivePath.$([Guid]::NewGuid()).tmp"
$upstream = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $BepInExArchive).Path)
try {
    $bundle = [IO.Compression.ZipFile]::Open($staged, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($source in $upstream.Entries) {
            if (-not $source.Name) { continue }
            $target = $bundle.CreateEntry($source.FullName, [IO.Compression.CompressionLevel]::Optimal)
            $target.LastWriteTime = $source.LastWriteTime
            $inputStream = $source.Open()
            $outputStream = $target.Open()
            try { $inputStream.CopyTo($outputStream) }
            finally {
                $outputStream.Dispose()
                $inputStream.Dispose()
            }
        }
        $files = [ordered]@{
            'BepInEx/plugins/SP2MultiplayerTranslator.dll' = $dll
            'INSTALL.txt' = (Join-Path $PSScriptRoot 'doc/INSTALL.txt')
            'THIRD_PARTY_NOTICES.md' = (Join-Path $PSScriptRoot 'THIRD_PARTY_NOTICES.md')
        }
        $licenses = Join-Path $PSScriptRoot 'third_party/licenses'
        foreach ($license in (Get-ChildItem -LiteralPath $licenses -File | Sort-Object Name)) {
            $files["third_party/licenses/$($license.Name)"] = $license.FullName
        }
        foreach ($entry in $files.GetEnumerator()) {
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($bundle, $entry.Value, $entry.Key) | Out-Null
        }
    }
    finally { $bundle.Dispose() }
    Move-Item -LiteralPath $staged -Destination $archivePath -Force
}
finally {
    $upstream.Dispose()
    if (Test-Path -LiteralPath $staged) { Remove-Item -LiteralPath $staged }
}
$releaseDll = Join-Path $release 'SP2MultiplayerTranslator.dll'
Copy-Item -LiteralPath $dll -Destination $releaseDll -Force
$checksums = foreach ($file in @($archivePath, $releaseDll)) {
    $hash = (Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant()
    "$hash  $([IO.Path]::GetFileName($file))"
}
[IO.File]::WriteAllText((Join-Path $release 'SHA256SUMS.txt'), ($checksums -join "`n") + "`n")
Write-Output $archivePath
