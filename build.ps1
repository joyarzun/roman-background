param([switch]$Pack, [switch]$Tests)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs = @('/r:System.Xaml.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',"/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\PresentationFramework.dll")
if ($Pack) {
    & "$fx\csc.exe" /nologo /platform:x64 /optimize+ /out:checks\Pack.exe @refs src\Atlas.cs checks\Pack.cs
    if ($LASTEXITCODE) { throw 'Cache builder compilation failed' }
    & .\checks\Pack.exe
    if ($LASTEXITCODE) { throw 'Cache build failed' }
    return
}
& "$fx\csc.exe" /nologo /platform:x64 /optimize+ /target:winexe /win32icon:src\Roman.ico /win32manifest:src\Roman.manifest /out:Roman.exe @refs src\*.cs
if ($LASTEXITCODE) { throw 'Roman compilation failed' }
if ($Tests) {
    & "$fx\csc.exe" /nologo /target:winexe /platform:x64 /out:checks\Monitor.exe /win32manifest:src\Roman.manifest @refs src\Shell.cs checks\Monitor.cs
    if ($LASTEXITCODE) { throw 'Desktop preview compilation failed' }
    & "$fx\csc.exe" /nologo /platform:x64 /optimize+ /out:checks\Tests.exe @refs src\Sky.cs src\ScaleBar.cs src\Atlas.cs checks\Tests.cs
    if ($LASTEXITCODE) { throw 'Test compilation failed' }
    & .\checks\Tests.exe
    if ($LASTEXITCODE) { throw 'Tests failed' }
}
