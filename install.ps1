# Publishes MdLite and adds it to Windows Explorer for the current user (no admin).
$ErrorActionPreference = 'Stop'
$target = Join-Path $env:LOCALAPPDATA 'Programs\MdLite'
$exe = Join-Path $target 'MdLite.exe'

if (Get-Process MdLite -ErrorAction SilentlyContinue) { throw 'Close MdLite first.' }

dotnet publish (Join-Path $PSScriptRoot 'MdLite.csproj') -c Release -r win-x64 --self-contained false `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $target
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

function Set-Key($path, $name, $value) {
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey("Software\Classes\$path")
    $key.SetValue($name, $value)
    $key.Close()
}

$command = "`"$exe`" `"%1`""

# File type used by "Open with" and as the default app
Set-Key 'MdLite.Document' '' 'Markdown Document'
Set-Key 'MdLite.Document\DefaultIcon' '' "`"$exe`",0"
Set-Key 'MdLite.Document\shell\open\command' '' $command

foreach ($ext in '.md', '.markdown') {
    Set-Key "$ext\OpenWithProgids" 'MdLite.Document' ''
    # Right-click menu entry
    $menu = "SystemFileAssociations\$ext\shell\MdLite"
    Set-Key $menu '' 'Open with MdLite'
    Set-Key $menu 'Icon' "`"$exe`",0"
    Set-Key "$menu\command" '' $command
}

Write-Host "Installed to $target"
