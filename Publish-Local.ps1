# Run after building and testing. This only stages local files.
$ErrorActionPreference = 'Stop'
$exe = Get-Item -LiteralPath (Join-Path $PSScriptRoot 'EmberGuide.exe')
$version = $exe.VersionInfo.ProductVersion
if ($version -notmatch '^[0-9]{1,4}\.[0-9]{1,4}\.[0-9]{1,4}$') { throw 'Expected a semantic version.' }
$dist = Join-Path $PSScriptRoot 'dist'
[IO.Directory]::CreateDirectory($dist) | Out-Null
$target = Join-Path $dist ("EmberGuide-{0}.exe" -f $version)
$hash = (Get-FileHash -LiteralPath $exe.FullName -Algorithm SHA256).Hash
if (Test-Path -LiteralPath $target) {
    if ((Get-FileHash -LiteralPath $target).Hash -ne $hash) { throw 'Version in use. Bump the assembly version before staging a new build.' }
} else {
    [IO.File]::Copy($exe.FullName, $target, $false)
}
$info = [ordered]@{version=$version;bytes=$exe.Length;sha256=$hash}
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'update.json'), ($info | ConvertTo-Json), [Text.UTF8Encoding]::new($false))
Write-Output "Staged $target and update.json"
