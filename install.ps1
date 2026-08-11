# install.ps1 — installe MultiClaudeAccount (MCA) localement.
# Compile l'app puis cree un raccourci sur le Bureau. Aucun droit admin requis.
$ErrorActionPreference = "Stop"
Write-Host ""
Write-Host "  Installation de MultiClaudeAccount (MCA)" -ForegroundColor Cyan
Write-Host "  ----------------------------------------"

# 1) Verifier le SDK .NET
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
  Write-Host "  Le SDK .NET 10 est requis (introuvable)." -ForegroundColor Yellow
  Write-Host "  Installe-le avec :  winget install Microsoft.DotNet.SDK.10"
  Write-Host "  puis relance ce script."
  exit 1
}

# 2) Compiler vers un emplacement stable et REEL (hors AppData, jamais virtualise)
$src  = $PSScriptRoot
$dest = Join-Path $env:USERPROFILE "MCA"
Write-Host "  Compilation en cours..." -ForegroundColor Gray
dotnet publish "$src\MCA.csproj" -c Release -o $dest --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "La compilation a echoue." }

# 3) Raccourci Bureau (avec le logo)
$exe = Join-Path $dest "MCA.exe"
$lnk = Join-Path ([Environment]::GetFolderPath("Desktop")) "MultiClaudeAccount.lnk"
$ws = New-Object -ComObject WScript.Shell
$sc = $ws.CreateShortcut($lnk)
$sc.TargetPath       = $exe
$sc.WorkingDirectory = $dest
$sc.IconLocation     = "$exe,0"
$sc.Description       = "Gestionnaire de comptes Claude Desktop"
$sc.Save()

Write-Host ""
Write-Host "  MCA est installe." -ForegroundColor Green
Write-Host "  -> Dossier : $dest"
Write-Host "  -> Raccourci « MultiClaudeAccount » ajoute sur le Bureau."
Write-Host ""
Start-Process $exe
