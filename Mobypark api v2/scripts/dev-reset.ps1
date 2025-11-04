param(
    [switch]$Run
)

Write-Host "Restoring local tools..." -ForegroundColor Cyan
 dotnet tool restore | Out-Host

Write-Host "Dropping local database (if exists)..." -ForegroundColor Cyan
 dotnet ef database drop --force --no-build | Out-Host

Write-Host "Building project..." -ForegroundColor Cyan
 dotnet build | Out-Host

Write-Host "Applying migrations..." -ForegroundColor Cyan
 dotnet ef database update | Out-Host

if ($Run) {
    Write-Host "Starting API... (Ctrl+C to stop)" -ForegroundColor Green
    dotnet run | Out-Host
}
