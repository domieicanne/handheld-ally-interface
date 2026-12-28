# Saves this PC's GameHub list, taskbar pins, startup shortcuts and settings to "own\My own settings.zip".
# After a reinstall of Windows: put that file next to the setup, and it brings them back. Private: do not hand it to anyone.
$ErrorActionPreference = 'Stop'
$hub = 'C:\Games\gamehub laucher'; $t = Join-Path $env:TEMP "own-$([guid]::NewGuid().ToString('N'))"; $out = "$PSScriptRoot\own"
foreach ($d in 'hub\icons', 'startup', 'rusty', 'used', 'ghelper') { [void](New-Item -ItemType Directory -Force "$t\$d") }
[void](New-Item -ItemType Directory -Force $out)
Copy-Item "$hub\launcher-data.ini" "$t\hub"
Copy-Item "$hub\icons\*" "$t\hub\icons"
Copy-Item 'C:\Games\Explorer switch\Startup apps\*' "$t\startup" -Recurse
if (Test-Path "$t\startup\Bar icons.lnk") { Remove-Item "$t\startup\Bar icons.lnk" }
foreach ($f in 'settings.toml', 'layouts.json', 'folder-columns.json', 'tags.json', 'desktop-colour.txt') { if (Test-Path "$env:APPDATA\rustyfiles\$f") { Copy-Item "$env:APPDATA\rustyfiles\$f" "$t\rusty" } }
foreach ($f in 'topbar-usage.txt', 'topbar-recent.txt', 'topbar-pin-order.txt', 'topbar-emoji.txt') { if (Test-Path "$env:APPDATA\$f") { Copy-Item "$env:APPDATA\$f" "$t\used" } }
if (Test-Path "$env:APPDATA\topbar-taskband") { Copy-Item "$env:APPDATA\topbar-taskband" "$t\used" -Recurse }
if (Test-Path "$env:APPDATA\GHelper\config.json") { Copy-Item "$env:APPDATA\GHelper\config.json" "$t\ghelper" }
[IO.File]::WriteAllText("$t\saved-from.txt", $env:USERPROFILE)
Add-Type -AssemblyName System.IO.Compression.FileSystem
if (Test-Path "$out\My own settings.zip") { Remove-Item "$out\My own settings.zip" }
[IO.Compression.ZipFile]::CreateFromDirectory($t, "$out\My own settings.zip", 'Optimal', $false)
Remove-Item -LiteralPath $t -Recurse -Force
Get-Item "$out\My own settings.zip" | ForEach-Object { "$([math]::Round($_.Length / 1KB)) KB  $($_.FullName)" }
