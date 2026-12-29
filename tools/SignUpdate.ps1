# Maintainer only. The matching user key must already exist on the signing PC.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'FuruTerminalTidy.exe'
$version = [Reflection.AssemblyName]::GetAssemblyName($exe).Version
$version = $version.ToString(3)
if ($version -notmatch '^[0-9]\.[0-9]\.[0-9]$' -or $version -ne (Get-Content (Join-Path $root 'VERSION') -Raw).Trim()) {
    throw 'Check VERSION and rebuild first.'
}
$params = New-Object Security.Cryptography.CspParameters(24)
$params.KeyContainerName = 'FuruTerminalTidy.Updates.1'
$params.Flags = [Security.Cryptography.CspProviderFlags]::UseExistingKey
$rsa = New-Object Security.Cryptography.RSACryptoServiceProvider($params)
$sha = [Security.Cryptography.SHA256]::Create()
try {
    if (!(Get-Content (Join-Path $root 'src\Updates.cs') -Raw).Contains($rsa.ToXmlString($false))) {
        throw 'The signing key does not match the pinned public key.'
    }
    $hash = [Convert]::ToBase64String($sha.ComputeHash([IO.File]::ReadAllBytes($exe)))
    $payload = [Text.Encoding]::ASCII.GetBytes("FuruTerminalTidy $version $hash")
    $signature = [Convert]::ToBase64String($rsa.SignData($payload, 'SHA256'))
    [IO.File]::WriteAllText((Join-Path $root 'update.txt'), "$version $hash $signature", [Text.Encoding]::ASCII)
}
finally {
    $rsa.Dispose()
    $sha.Dispose()
}
