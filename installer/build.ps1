# Makes NOTCHBOOK-Setup.exe. Needs the .NET 10 SDK. Run it from anywhere: powershell -ExecutionPolicy Bypass -File installer\build.ps1
param([string]$Source = "$PSScriptRoot\..\src", [string]$Out = "$PSScriptRoot\..\build")
$ErrorActionPreference = 'Stop'; $app = "$Out\app"; $zip = "$Out\app.zip"
if (Test-Path $app) { Remove-Item $app -Recurse -Force }; if (Test-Path $zip) { Remove-Item $zip -Force }
New-Item -ItemType Directory -Force $Out | Out-Null; $Out = (Resolve-Path $Out).Path; $app = "$Out\app"; $zip = "$Out\app.zip"
dotnet publish $Source -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -p:DebugType=none -o $app -v q -nologo
if ($LASTEXITCODE) { throw 'The app did not build.' }
# The .NET files that come along have their own licence.
$net = Split-Path (Get-Command dotnet).Source; Copy-Item "$net\LICENSE.txt" "$app\dotnet-license.txt"; Copy-Item "$net\ThirdPartyNotices.txt" "$app\dotnet-notices.txt"
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$common = @('/nologo', '/target:winexe', '/optimize+', '/platform:x64', "/win32icon:$Source\icon.ico", "/win32manifest:$PSScriptRoot\setup.manifest", '/r:System.IO.Compression.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Core.dll', '/r:Microsoft.CSharp.dll')
& $csc $common "/out:$app\Uninstall.exe" "$PSScriptRoot\Setup.cs"; if ($LASTEXITCODE) { throw 'The uninstaller did not build.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::CreateFromDirectory($app, $zip, 'Optimal', $false)
& $csc $common "/resource:$zip,app.zip" "/out:$Out\NOTCHBOOK-Setup.exe" "$PSScriptRoot\Setup.cs"; if ($LASTEXITCODE) { throw 'The installer did not build.' }
Remove-Item $zip; Get-Item "$Out\NOTCHBOOK-Setup.exe" | Select-Object Name, Length
