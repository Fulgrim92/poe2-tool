# Windows PowerShell, Node.js and .NET Framework 4.8
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $data=Join-Path $env:TEMP ('EmberPlans-'+[Guid]::NewGuid().ToString('N')+'.json')
    node .\prepare.cjs $data
    if ($LASTEXITCODE -ne 0) {throw 'Build plan validation failed'}
    $refs=@('PresentationCore','PresentationFramework','WindowsBase') | ForEach-Object { "/reference:$framework\WPF\$_.dll" }
    $plans=1..10 | ForEach-Object { "/resource:..\source\plans\$_.build,plan$_" }
    & "$framework\csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /out:EmberCompanion.exe /reference:System.Xaml.dll,System.Web.Extensions.dll $refs $plans "/resource:$data,guide" Companion.cs
    if ($LASTEXITCODE -ne 0) {throw 'Build failed'}
} finally {
    if($data -and (Test-Path -LiteralPath $data)){Remove-Item -LiteralPath $data}
    Pop-Location
}
