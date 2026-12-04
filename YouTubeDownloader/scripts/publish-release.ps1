param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$FFmpegExePath = ""
)

$ErrorActionPreference = "Stop"
$RootDir = Split-Path -Parent $PSScriptRoot
$SolutionPath = Join-Path $RootDir "YouTubeDownloader.sln"
$ProjectPath = Join-Path $RootDir "YouTubeDownloader\YouTubeDownloader.csproj"
$PublishDir = Join-Path $RootDir "artifacts\publish\$Runtime"

Write-Host "1. Restoring and running unit tests..." -ForegroundColor Cyan
dotnet restore $SolutionPath
dotnet test $SolutionPath -c $Configuration --no-restore

Write-Host "2. Publishing self-contained $Runtime build..." -ForegroundColor Cyan
if (Test-Path $PublishDir) {
    Remove-Item $PublishDir -Recurse -Force
}

dotnet publish $ProjectPath `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $PublishDir

if (-not [string]::IsNullOrWhiteSpace($FFmpegExePath) -and (Test-Path $FFmpegExePath)) {
    Write-Host "3. Bundling ffmpeg.exe into publish output..." -ForegroundColor Cyan
    Copy-Item $FFmpegExePath (Join-Path $PublishDir "ffmpeg.exe") -Force
} else {
    Write-Host "3. Note: Pass -FFmpegExePath 'C:\path\to\ffmpeg.exe' to bundle FFmpeg with the installer." -ForegroundColor Yellow
}

$Iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
if (Test-Path $Iscc) {
    Write-Host "4. Building Windows installer with Inno Setup..." -ForegroundColor Cyan
    & $Iscc (Join-Path $RootDir "installer\YouTubeDownloader.iss")
    Write-Host "Installer built in artifacts\installer\" -ForegroundColor Green
} else {
    Write-Host "4. Inno Setup 6 not found at $Iscc. Install Inno Setup 6 to build the .exe installer." -ForegroundColor Yellow
}
