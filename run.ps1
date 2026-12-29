# Runs MyEnglishAI. Installs the .NET 10 SDK into .dotnet/ if this machine does not have it.
$ErrorActionPreference = 'Stop'
$local = Join-Path $PSScriptRoot '.dotnet\dotnet.exe'
$dotnet = $null

if (Test-Path $local) {
    $dotnet = $local
    $env:DOTNET_ROOT = Split-Path $local
}
elseif ((Get-Command dotnet -ErrorAction SilentlyContinue) -and (@(dotnet --list-sdks) -match '^10\.')) {
    $dotnet = 'dotnet'
}
else {
    Write-Host 'Installing the .NET 10 SDK into .dotnet (about 300 MB)...'
    [Net.ServicePointManager]::SecurityProtocol = 'Tls12'
    $installer = Join-Path $env:TEMP 'dotnet-install.ps1'
    Invoke-WebRequest 'https://dot.net/v1/dotnet-install.ps1' -OutFile $installer -UseBasicParsing
    if ((Get-AuthenticodeSignature $installer).Status -ne 'Valid') { throw 'The .NET installer signature is not valid.' }
    & powershell -NoProfile -ExecutionPolicy Bypass -File $installer -Channel 10.0 -InstallDir (Split-Path $local) -NoPath
    $dotnet = $local
    $env:DOTNET_ROOT = Split-Path $local
}

& $dotnet run --project (Join-Path $PSScriptRoot 'src\MyEnglishAI.Web') --launch-profile http
