# The game uses default interface methods. Use the modern .NET Desktop runtime
# (also provides System.Security.Permissions for the game's Newtonsoft.Json).
param([Parameter(Mandatory)][string]$ManagedPath, [string]$CompilerDll)
$ErrorActionPreference = 'Stop'
if (!$CompilerDll) { $CompilerDll = & (Join-Path $PSScriptRoot 'get-compiler.ps1') }
$root = Split-Path -Parent $PSScriptRoot
$refs = 'mscorlib', 'System', 'System.Core', 'netstandard', 'Assembly-CSharp', 'Assembly-CSharp-firstpass', '0Harmony',
    'Newtonsoft.Json', 'UnityEngine.CoreModule', 'UnityEngine.UI', 'UnityEngine.UIModule', 'Unity.TextMeshPro',
    'UnityEngine.InputLegacyModule', 'UnityEngine.TextRenderingModule' |
    ForEach-Object { '/reference:' + (Join-Path $ManagedPath "$_.dll") }
$code = Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' -Recurse | ForEach-Object FullName
$output = Join-Path $root 'verification/MapChecks.exe'
New-Item -ItemType Directory -Force (Split-Path $output) | Out-Null
& dotnet $CompilerDll /nologo /noconfig /nostdlib+ /target:exe /langversion:12.0 "/out:$output" @refs @code (Join-Path $PSScriptRoot 'MapChecks.cs')
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$config = [IO.Path]::ChangeExtension($output, 'runtimeconfig.json')
'{"runtimeOptions":{"tfm":"net9.0","rollForward":"Major","framework":{"name":"Microsoft.WindowsDesktop.App","version":"9.0.0"}}}' |
    Set-Content -LiteralPath $config -Encoding utf8NoBOM
& dotnet exec --runtimeconfig $config $output (Resolve-Path -LiteralPath $ManagedPath).Path
exit $LASTEXITCODE
