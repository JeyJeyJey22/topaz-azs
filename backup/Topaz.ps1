[CmdletBinding()]
param([switch]$FullBackup)
$ErrorActionPreference = 'Stop'
if ($FullBackup) {
    $tool = 'gbak.exe'
    Write-Host 'Полная копия базы для локального хранения. Не отправляйте её в чат.'
} else {
    $tool = 'isql.exe'
    Write-Host 'Текстовый отчёт о структуре базы для анализа. Данные продаж не выгружаются.'
}
$bin = (Read-Host "Полный путь к $tool из установки Firebird этой АЗС").Trim().Trim('"')
if ($bin -notmatch '^[A-Za-z]:\\' -or [IO.Path]::GetFileName($bin) -ne $tool -or
    !(Test-Path -LiteralPath $bin -PathType Leaf)) { throw "Нужен путь к локальному файлу $tool" }
$db = (Read-Host 'Путь к базе или её псевдоним на этом ПК, без localhost:').Trim().Trim('"')
if ($db -notmatch '^(?:[A-Za-z]:\\[^":\r\n]+|[\w.-]+)$') { throw 'Проверьте путь или псевдоним базы' }
$dir = $PSScriptRoot
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
if ($FullBackup) {
    $dir = (Read-Host 'Папка на локальном диске для полной копии (закрытая, без облачной синхронизации)').Trim().Trim('"')
    if ($dir -notmatch '^[A-Za-z]:\\' -or !(Test-Path -LiteralPath $dir -PathType Container)) {
        throw 'Укажите существующую папку на локальном диске'
    }
    $dest = Join-Path $dir "PRIVATE-topaz-full-$stamp.fbk"
    $arguments = '-backup_database -garbage_collect "localhost:' + $db + '" "' + $dest + '"'
} else {
    $sql = Join-Path $PSScriptRoot 'schema.sql'
    if ((Get-FileHash -LiteralPath $sql -Algorithm SHA256).Hash -ne '1418993BCFE94DBABCF7139024FA3A7BCDB5F67C99AD7E20CEC296DD9FF93C7A') {
        throw 'Файл schema.sql изменён. Распакуйте исходный архив заново.'
    }
    $dest = Join-Path $dir "topaz-schema-$stamp.txt"
    $arguments = '-bail -q -ch UTF8 -i "' + $sql + '" -o "' + $dest + '" "localhost:' + $db + '"'
}
if (Test-Path -LiteralPath $dest) { throw 'Такой файл уже существует' }
Write-Host "Источник: localhost:$db"
Write-Host "Результат: $dest"
$user = (Read-Host 'Имя пользователя Firebird').Trim()
if (!$user) { throw 'Укажите имя пользователя' }
$info = New-Object System.Diagnostics.ProcessStartInfo
$info.FileName = $bin
$info.WorkingDirectory = [IO.Path]::GetDirectoryName($bin)
$info.UseShellExecute = $false
$info.Arguments = $arguments
$info.EnvironmentVariables['ISC_USER'] = $user
$secret = Read-Host 'Пароль Firebird (ввод скрыт)' -AsSecureString
if (!$secret.Length) { throw 'Нужен пароль' }
try {
    $info.EnvironmentVariables['ISC_PASSWORD'] = [Net.NetworkCredential]::new('', $secret).Password
    $proc = [Diagnostics.Process]::Start($info)
} finally {
    $info.EnvironmentVariables.Remove('ISC_PASSWORD')
    $secret.Dispose()
}
$proc.WaitForExit()
if ($proc.ExitCode -ne 0 -or !(Test-Path -LiteralPath $dest) -or (Get-Item -LiteralPath $dest).Length -eq 0) {
    throw 'Ошибка Firebird. Не используйте неполный файл.'
}
if ($FullBackup) {
    Write-Host 'Копия создана. Проверьте восстановление на отдельном стенде под новым именем.'
} else {
    if (!(Select-String -LiteralPath $dest -SimpleMatch 'TOPAZ_SCHEMA_COMPLETE' -Quiet) -or
        !(Select-String -LiteralPath $dest -SimpleMatch 'TABLE_OR_VIEW' -Quiet)) {
        throw 'Отчёт пуст или не завершён. Не используйте этот файл.'
    }
    Write-Host 'Отчёт готов. Перед отправкой просмотрите содержимое.'
}
Write-Host $dest
