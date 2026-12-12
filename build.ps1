param(
    [Parameter(Mandatory)][string]$GameDir,
    [string]$Compiler = 'csc.exe'
)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GameDir 'SimplePlanes 2_Data\Managed'
$core = Join-Path $GameDir 'BepInEx\core'
$refs = 'mscorlib','System','System.Core','netstandard','System.Runtime','System.Xml','System.Xml.Linq',
        'Newtonsoft.Json','Game','Jundroo.Common','Jundroo.Packages','FishNet.Runtime','Unity.TextMeshPro' |
    ForEach-Object { Join-Path $managed "$_.dll" }
$refs += (Get-ChildItem -LiteralPath $managed -Filter 'UnityEngine*.dll' -File).FullName
$refs += (Join-Path $core 'BepInEx.dll'), (Join-Path $core '0Harmony.dll')
$outDir = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$dll = Join-Path $outDir 'SP2MultiplayerTranslator.dll'
$argsList = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:latest','/optimize+','/deterministic+',"/out:$dll")
$argsList += @($refs | ForEach-Object { "/reference:$_" })
$argsList += (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File | Sort-Object Name).FullName
& $Compiler @argsList
if ($LASTEXITCODE -ne 0) { throw "Compilation failed ($LASTEXITCODE)" }
Get-FileHash -LiteralPath $dll
