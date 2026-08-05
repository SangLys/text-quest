# Builds TextQuest.exe using the C# compiler that ships with Windows.
# No .NET SDK or Visual Studio needed.  Run:  powershell -File build.ps1

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Push-Location $root

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}

$sources = Get-ChildItem -Path $root -Filter *.cs | ForEach-Object { $_.Name }

& $csc /nologo /target:winexe /out:TextQuest.exe `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    $sources

$ok = $LASTEXITCODE -eq 0
Pop-Location
if ($ok) { Write-Host "Built TextQuest.exe" -ForegroundColor Green }
