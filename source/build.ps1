$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs = @('PresentationCore', 'PresentationFramework', 'WindowsBase') | ForEach-Object { "/reference:$framework\WPF\$_.dll" }
$plans = 1..10 | ForEach-Object { "/resource:plans\$_.build,p$_" }
$winmd = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\UnionMetadata\10.*\Windows.winmd" | Sort-Object FullName -Descending | Select-Object -First 1
if (!$winmd) { throw 'Install Windows 10/11 SDK for Windows.winmd.' }
$refs += @("/reference:$($winmd.FullName)", "/reference:System.Runtime.WindowsRuntime.dll,System.Runtime.dll,System.Runtime.InteropServices.WindowsRuntime.dll")
$refs += "/resource:passive-stats.txt,stats"
$refs += @("/resource:NeverSink\Strict.filter,ns_strict", "/resource:NeverSink\VeryStrict.filter,ns_verystrict", "/resource:NeverSink\SemiStrict.filter,ns_semi", "/resource:NeverSink\LICENSE.txt,ns_license")
& "$framework\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:..\EmberGuide.exe /reference:System.Xaml.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Web.Extensions.dll,System.Xml.Linq.dll,System.IO.Compression.dll /resource:references.tsv,referenceIcons $refs $plans /resource:layout.txt,geometry *.cs
if ($LASTEXITCODE -ne 0) {throw 'Build failed.'}
