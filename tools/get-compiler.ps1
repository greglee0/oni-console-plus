# Downloads the pinned Roslyn compiler into .tools/ and prints the path of csc.dll.
# The hash is checked on every download, so each build uses exactly the same compiler.
$ErrorActionPreference = 'Stop'
$version = '4.14.0'
$sha256 = '941A9CF3EA618D88D01A3DD6B1A45A06BCF07716A9F81CE4031CAA3EDD24A845'
$folder = Join-Path (Split-Path -Parent $PSScriptRoot) ".tools/roslyn-$version"
$compiler = Join-Path $folder 'tasks/netcore/bincore/csc.dll'
if (!(Test-Path -LiteralPath $compiler)) {
    $package = Join-Path ([IO.Path]::GetTempPath()) "roslyn-$version-$PID.zip"
    try {
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.net.compilers.toolset/$version/microsoft.net.compilers.toolset.$version.nupkg" -OutFile $package
        $actual = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash
        if ($actual -ne $sha256) { throw "Compiler package hash mismatch: $actual" }
        Expand-Archive -LiteralPath $package -DestinationPath $folder -Force
    }
    finally { Remove-Item -LiteralPath $package -ErrorAction SilentlyContinue }
}
$compiler
