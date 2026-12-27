$ErrorActionPreference = 'Stop'
if (Get-Process MdLite -ErrorAction SilentlyContinue) { throw 'Close MdLite first.' }

$classes = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Classes', $true)
$classes.DeleteSubKeyTree('MdLite.Document', $false)
foreach ($ext in '.md', '.markdown') {
    $classes.DeleteSubKeyTree("SystemFileAssociations\$ext\shell\MdLite", $false)
    $open = $classes.OpenSubKey("$ext\OpenWithProgids", $true)
    if ($open) { $open.DeleteValue('MdLite.Document', $false); $open.Close() }
}
$classes.Close()

$target = Join-Path $env:LOCALAPPDATA 'Programs\MdLite'
if (Test-Path $target) { Remove-Item $target -Recurse -Force }
Write-Host 'MdLite removed.'
