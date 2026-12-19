# Builds the mod against a local copy of the game. See docs/build.md.
param(
    [Parameter(Mandatory)][string]$ManagedPath,
    [string]$CompilerDll,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'dist/ONI-Console-Plus')
)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath (Join-Path $ManagedPath 'Assembly-CSharp.dll'))) { throw "Not the game's Managed folder: $ManagedPath" }
if (!$CompilerDll) { $CompilerDll = & (Join-Path $PSScriptRoot 'tools/get-compiler.ps1') }

$source = Join-Path $PSScriptRoot 'src'
$references = 'mscorlib', 'System', 'System.Core', 'netstandard', 'Assembly-CSharp', 'Assembly-CSharp-firstpass', '0Harmony',
    'Newtonsoft.Json', 'UnityEngine.CoreModule', 'UnityEngine.UI', 'UnityEngine.UIModule', 'Unity.TextMeshPro',
    'UnityEngine.InputLegacyModule', 'UnityEngine.TextRenderingModule' |
    ForEach-Object { '/reference:' + (Join-Path $ManagedPath "$_.dll") }
$code = Get-ChildItem -LiteralPath $source -Recurse -Filter '*.cs' | Sort-Object FullName | ForEach-Object FullName
$translations = Get-ChildItem -LiteralPath (Join-Path $source 'translations') -Filter '*.json' | Sort-Object Name |
    ForEach-Object { "/resource:$($_.FullName),OniConsolePlus.translations.$($_.Name)" }

New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$output = Join-Path $OutputDirectory 'ONIConsolePlus.dll'
& dotnet $CompilerDll /nologo /noconfig /nostdlib+ /target:library /optimize+ /deterministic+ /langversion:12.0 "/out:$output" @references @translations @code
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'package/mod.yaml'), (Join-Path $PSScriptRoot 'package/mod_info.yaml') -Destination $OutputDirectory -Force
"Built $output"
