# C# Standalone Build Script for PDF Page Remover

$ErrorActionPreference = "Stop"

# Ensure we are in the correct directory
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if ($scriptDir) { Set-Location $scriptDir }

Write-Host "=============================================" -ForegroundColor Magenta
Write-Host "  Building PDF Page Remover Standalone App" -ForegroundColor Magenta
Write-Host "=============================================" -ForegroundColor Magenta

# 1. Check & download dependencies
$libDir = Join-Path $PSScriptRoot "lib"
$pdfSharpDll = Join-Path $libDir "PdfSharp.dll"

if (!(Test-Path $pdfSharpDll)) {
    Write-Host "PdfSharp.dll not found. Downloading NuGet package..." -ForegroundColor Yellow
    
    if (!(Test-Path $libDir)) {
        New-Item -ItemType Directory -Path $libDir -Force | Out-Null
    }
    
    $url = "https://www.nuget.org/api/v2/package/PdfSharp/1.50.5147"
    $tempZip = Join-Path $PSScriptRoot "pdfsharp_temp.zip"
    $tempExtract = Join-Path $PSScriptRoot "pdfsharp_temp_extracted"
    
    try {
        Write-Host "Downloading PdfSharp..." -ForegroundColor Gray
        Invoke-WebRequest -Uri $url -OutFile $tempZip
        
        Write-Host "Extracting PdfSharp..." -ForegroundColor Gray
        Expand-Archive -Path $tempZip -DestinationPath $tempExtract -Force
        
        # Copy the DLL
        $sourceDll = Join-Path $tempExtract "lib\net20\PdfSharp.dll"
        if (Test-Path $sourceDll) {
            Copy-Item -Path $sourceDll -Destination $pdfSharpDll -Force
            Write-Host "Successfully retrieved PdfSharp.dll." -ForegroundColor Green
        } else {
            throw "Could not find PdfSharp.dll in the extracted package."
        }
    }
    finally {
        # Clean up temp files
        if (Test-Path $tempZip) { Remove-Item -Force $tempZip }
        if (Test-Path $tempExtract) { Remove-Item -Recurse -Force $tempExtract }
    }
} else {
    Write-Host "Dependency PdfSharp.dll is present." -ForegroundColor Green
}

# 2. Locate compiler
$cscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path $cscPath)) {
    throw "C# Compiler (csc.exe) not found in the standard Windows .NET directory: $cscPath"
}
Write-Host "Found C# Compiler: $cscPath" -ForegroundColor Gray

# 3. Perform Compilation
Write-Host "Compiling..." -ForegroundColor Cyan

$sources = Get-ChildItem -Path (Join-Path $PSScriptRoot "src") -Filter "*.cs" | ForEach-Object { $_.FullName }
$outputExe = Join-Path $PSScriptRoot "PdfPageRemover.exe"

# Compiler Arguments:
# /target:winexe  -> Windows GUI executable (suppresses CMD window opening, but can attach to parent terminal)
# /out:           -> output file path
# /reference:     -> compile-time reference to PdfSharp.dll
# /resource:      -> embeds PdfSharp.dll inside the binary, named "PdfSharp.dll"
$args = @(
    "/target:winexe",
    "/out:$outputExe",
    "/reference:$pdfSharpDll",
    "/resource:$pdfSharpDll,PdfSharp.dll"
) + $sources

# Run compiler
& $cscPath $args

if (Test-Path $outputExe) {
    Write-Host "=============================================" -ForegroundColor Green
    Write-Host "  Build Successful!" -ForegroundColor Green
    Write-Host "  Output binary: $outputExe" -ForegroundColor Green
    Write-Host "=============================================" -ForegroundColor Green
} else {
    throw "Compilation completed but output file was not created."
}
