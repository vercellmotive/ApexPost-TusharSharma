# Week 6, A1: saves a SonarQube user token for the analysis scripts, outside the repository, in
# %USERPROFILE%\.apexpost-sonar-token. The token is typed into a masked prompt and never shown or logged.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\week6\save-sonar-token.ps1
$secure = Read-Host -AsSecureString "Paste your SonarQube user token and press Enter"
$plain = [System.Net.NetworkCredential]::new('', $secure).Password.Trim()
if ($plain.Length -eq 0) {
    Write-Host "Nothing was entered; no file was written."
    exit 1
}

$path = Join-Path $env:USERPROFILE '.apexpost-sonar-token'
Set-Content -NoNewline -Encoding ascii -Path $path -Value $plain
Write-Host "Saved to $path ($($plain.Length) characters). You can close this tab."
