# Builds "Handheld Ally Interface Setup.exe": one setup for everyone, with nothing personal inside.
# parts\ holds the finished programs (topbar.exe, reshell.exe, rustyfiles.exe, rs-du.exe, GameHub.exe and its README.txt).
# Without that folder they are taken out of the finished setup next to this script.
param([string]$Out = "$PSScriptRoot\dist", [string]$Parts = "$PSScriptRoot\parts", [string]$Setup = "$PSScriptRoot\Handheld Ally Interface Setup.exe")
$ErrorActionPreference = 'Stop'
$src = "$PSScriptRoot\src"; $b = "$PSScriptRoot\build"; $p = "$b\payload"
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
function Invoke-Csc([string[]]$a) { & $csc /nologo /optimize /target:winexe @a; if ($LASTEXITCODE) { throw "csc failed: $($a -match '^/out')" } }
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
if (!(Test-Path "$Parts\rustyfiles.exe")) {
    [void](New-Item -ItemType Directory -Force $Parts)
    $z = New-Object IO.Compression.ZipArchive ([Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes($Setup)).GetManifestResourceStream('payload.zip'))
    foreach ($n in 'hub/GameHub.exe', 'hub/README.txt', 'bar/topbar.exe', 'bar/reshell.exe', 'explorer/rustyfiles.exe', 'cleaner/rs-du.exe') {
        $e = $z.Entries | Where-Object { $_.FullName.Replace('\', '/') -eq $n }
        [IO.Compression.ZipFileExtensions]::ExtractToFile($e, "$Parts\$($e.Name)", $true)
    }
    $z.Dispose()
}
if (Test-Path $p) { Remove-Item -LiteralPath $p -Recurse -Force }
foreach ($d in 'hub\icons', 'switch\licenses', 'bar', 'explorer', 'cleaner', 'look', 'look-shared') { [void](New-Item -ItemType Directory -Force "$p\$d") }
[void](New-Item -ItemType Directory -Force $Out)

# program icon = GameHub's logo
$png = [IO.File]::ReadAllBytes("$src\GameHub.png")
$ico = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $ico
foreach ($n in 0, 1, 1) { $w.Write([uint16]$n) }; foreach ($n in 0, 0, 0, 0) { $w.Write([byte]$n) }; foreach ($n in 1, 32) { $w.Write([uint16]$n) }
$w.Write([uint32]$png.Length); $w.Write([uint32]22); $w.Write($png); $w.Flush()
[IO.File]::WriteAllBytes("$b\app.ico", $ico.ToArray())

# the parts
Copy-Item "$parts\GameHub.exe", "$parts\README.txt" "$p\hub"
Copy-Item "$src\starter-list.ini" "$p\hub\launcher-data.ini"
Copy-Item "$src\folder-downloads.png" "$p\hub\icons\6c00000101.png"
foreach ($i in '6c00000102', '6c00000103') { Copy-Item "$src\folder.png" "$p\hub\icons\$i.png" }
Copy-Item "$src\back.png" "$p\hub\icons\6c00000104.png"
Copy-Item "$parts\topbar.exe", "$parts\reshell.exe" "$p\bar"
Copy-Item "$parts\rustyfiles.exe" "$p\explorer"
Copy-Item "$parts\rs-du.exe" "$p\cleaner"
Copy-Item "$src\Turn Explorer off.bat" "$p\off.bat"
Copy-Item "$src\Open startup apps.bat" "$p\switch"
Copy-Item "$PSScriptRoot\licenses\*" "$p\switch\licenses"
[IO.File]::WriteAllText("$p\saved-from.txt", 'C:\Users\nobody')

# the look of the taskbar
$look = @{ 'barmenu' = "-bars`n-person`n"; 'compact-stats' = '1'; 'indicator-style' = '2'; 'navigation-icon-px' = '16'; 'no-gear' = '1'; 'no-search' = '1'; 'no-taskview' = '1'; 'spacing' = '2'; 'start-first' = '1' }
foreach ($k in $look.Keys) { [IO.File]::WriteAllText("$p\look\topbar-$k.txt", $look[$k]) }
$shared = @{ 'align-left' = '1'; 'autohide' = '0'; 'bar-opacity' = '70'; 'bar-size' = '1'; 'icon-size' = '90'; 'side' = 'bottom'; 'start-left' = '0'; 'style' = 'normal' }
foreach ($k in $shared.Keys) { [IO.File]::WriteAllText("$p\look-shared\$k.txt", $shared[$k]) }

# the programs of this folder, then everything into one file
$common = '/platform:x64', '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll', '/r:Microsoft.CSharp.dll', "/win32icon:$b\app.ico", "/win32manifest:$src\admin.manifest"
Invoke-Csc @('/platform:anycpu', "/out:$p\switch\Get app.exe", "$src\GetApp.cs")
Invoke-Csc ($common + "/resource:$src\Turn Explorer ON.bat,on.bat" + "/out:$p\switch\Back to Normal Windows.exe" + "$src\Common.cs" + "$src\Revert.cs")
if (Test-Path "$b\payload.zip") { Remove-Item "$b\payload.zip" }
[IO.Compression.ZipFile]::CreateFromDirectory($p, "$b\payload.zip", 'Optimal', $false)
Invoke-Csc ($common + "/resource:$b\payload.zip,payload.zip" + "/out:$Out\Handheld Ally Interface Setup.exe" + "$src\Common.cs" + "$src\Notice.cs" + "$src\Setup.cs")
Get-Item "$Out\Handheld Ally Interface Setup.exe" | ForEach-Object { "$([math]::Round($_.Length / 1MB, 1)) MB  $($_.FullName)" }
