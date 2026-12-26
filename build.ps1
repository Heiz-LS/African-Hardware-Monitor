[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$build = Join-Path $root 'build'
if (!(Test-Path $build)) { New-Item -ItemType Directory -Path $build | Out-Null }
$vendor = Join-Path $build 'vendor-0.9.6'
$archive = Join-Path $build 'LibreHardwareMonitor-0.9.6.zip'
$uri = 'https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/download/v0.9.6/LibreHardwareMonitor.zip'
$expected = '086D9F1B5A99E643EDC2CFAAAC16051685B551E4C5AC0B32A57C58C0E529C001'
if (!(Test-Path $archive)) { Invoke-WebRequest -UseBasicParsing -Uri $uri -OutFile $archive }
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expected) { throw 'Unexpected LibreHardwareMonitor archive SHA-256.' }
Expand-Archive -LiteralPath $archive -DestinationPath $vendor -Force
$library = Join-Path $vendor 'LibreHardwareMonitorLib.dll'
if (!(Test-Path $library)) { throw 'LibreHardwareMonitorLib.dll was not found.' }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path $csc)) { throw 'Install .NET Framework 4.7.2 or newer on Windows x64.' }
$exe = Join-Path $build 'AHM.exe'
$args = @('/nologo','/target:winexe','/platform:x64','/optimize+','/utf8output','/reference:System.dll','/reference:System.Core.dll','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll','/reference:System.Management.dll',"/reference:$library","/out:$exe","/win32icon:$(Join-Path $root 'AHM.ico')","/resource:$(Join-Path $root 'AfricanLion.png'),art.lion.png")
$dlls = @('BlackSharp.Core.dll','DiskInfoToolkit.dll','HidSharp.dll','LibreHardwareMonitorLib.dll','Microsoft.Bcl.AsyncInterfaces.dll','Microsoft.Bcl.HashCode.dll','RAMSPDToolkit-NDD.dll','System.Buffers.dll','System.CodeDom.dll','System.Collections.Immutable.dll','System.Formats.Nrbf.dll','System.IO.Pipelines.dll','System.Memory.dll','System.Numerics.Vectors.dll','System.Reflection.Metadata.dll','System.Resources.Extensions.dll','System.Runtime.CompilerServices.Unsafe.dll','System.Security.AccessControl.dll','System.Security.Principal.Windows.dll','System.Text.Encodings.Web.dll','System.Text.Json.dll','System.Threading.AccessControl.dll','System.Threading.Tasks.Extensions.dll')
foreach ($dll in $dlls) {
    $file = Join-Path $vendor $dll
    if (!(Test-Path $file)) { throw "Required assembly not found: $dll" }
    $args += "/resource:$file,lib.$dll"
}
$args += @((Join-Path $root 'Monitor.cs'), (Join-Path $root 'BrandArt.cs'), (Join-Path $root 'HardwareUI.cs'))
& $csc @args
if ($LASTEXITCODE -ne 0) { throw "C# compilation failed: $LASTEXITCODE" }
Write-Host "Built: $exe"
Get-FileHash -LiteralPath $exe -Algorithm SHA256
