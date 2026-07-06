# Publish Windows self-contained build and optionally compile Inno Setup installer
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$projectRoot = Split-Path -Parent $scriptDir

& "$scriptDir\publish-windows.ps1"
if ($LASTEXITCODE -ne 0) { Write-Error "Publish failed; aborting installer build."; exit $LASTEXITCODE }

$issPath = "$projectRoot\installer\nuget-push-installer.iss"
$innoExe = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"

if (Test-Path $innoExe) {
    Write-Host "Found Inno Setup at $innoExe. Compiling installer..."
    & $innoExe $issPath
    if ($LASTEXITCODE -eq 0) { Write-Host "Installer compiled." } else { Write-Error "Inno compilation failed ($LASTEXITCODE)"; exit $LASTEXITCODE }
} else {
    Write-Host "Inno Setup compiler not found. To build the installer, install Inno Setup and run:"
    Write-Host "`"C:\Program Files (x86)\Inno Setup 6\ISCC.exe`" $issPath"
}

Pop-Location
