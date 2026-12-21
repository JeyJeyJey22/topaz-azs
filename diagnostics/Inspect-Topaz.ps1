# Windows PowerShell 5.1. Use a restored test database on this machine.
$ErrorActionPreference = 'Stop'
$isql = (Read-Host 'Full path to Firebird isql.exe').Trim().Trim('"')
if (!(Test-Path -LiteralPath $isql -PathType Leaf) -or
    [IO.Path]::GetFileName($isql) -ne 'isql.exe' -or $isql -notmatch '^[A-Za-z]:\\') {
    throw 'Select the local Firebird isql.exe'
}
$db = (Read-Host 'Local TEST database alias or absolute path (no server prefix)').Trim().Trim('"')
if ($db -notmatch '^(?:[A-Za-z]:\\[^":\r\n]+|[\w.-]+)$') { throw 'Invalid local database' }
$user = (Read-Host 'Firebird read-only user').Trim()
if (!$user) { throw 'User required' }
$sql = Join-Path $PSScriptRoot 'schema.sql'
if (!(Test-Path -LiteralPath $sql -PathType Leaf)) { throw 'Missing schema.sql' }
$out = Join-Path $PSScriptRoot ('topaz-schema-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff') + '.txt')
$info = New-Object System.Diagnostics.ProcessStartInfo
$info.FileName = $isql
$info.WorkingDirectory = [IO.Path]::GetDirectoryName($isql)
$info.UseShellExecute = $false
$info.Arguments = '-bail -q -ch UTF8 -i "' + $sql + '" -o "' + $out + '" "localhost:' + $db + '"'
$info.EnvironmentVariables['ISC_USER'] = $user
$secret = Read-Host 'Firebird password (local only)' -AsSecureString
if (!$secret.Length) { throw 'Password required' }
try {
    $info.EnvironmentVariables['ISC_PASSWORD'] = [Net.NetworkCredential]::new('', $secret).Password
    $process = [Diagnostics.Process]::Start($info)
} finally {
    $info.EnvironmentVariables.Remove('ISC_PASSWORD')
    $secret.Dispose()
}
$process.WaitForExit()
if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $out) -or
    !(Select-String -LiteralPath $out -SimpleMatch 'TOPAZ_SCHEMA_COMPLETE' -Quiet) -or
    !(Select-String -LiteralPath $out -SimpleMatch 'TABLE_OR_VIEW' -Quiet)) {
    throw 'Export failed or empty. Do not use partial output.'
}
Write-Host "Metadata report saved. Review before sharing: $out"
