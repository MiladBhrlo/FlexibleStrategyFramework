# Flexible Strategy Framework Build Script
param(
    [string]$Configuration = "Release",
    [switch]$Clean,
    [switch]$Test,
    [switch]$Pack,
    [switch]$Publish,
    [string]$ApiKey,
    [switch]$IncludeSamples,
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"

# Colors for output
$Green = "Green"
$Yellow = "Yellow"
$Red = "Red"
$Cyan = "Cyan"

function Write-Info {
    param($Message)
    Write-Host "ℹ️  $Message" -ForegroundColor $Cyan
}

function Write-Success {
    param($Message)
    Write-Host "✅ $Message" -ForegroundColor $Green
}

function Write-Warning {
    param($Message)
    Write-Host "⚠️  $Message" -ForegroundColor $Yellow
}

function Write-Error {
    param($Message)
    Write-Host "❌ $Message" -ForegroundColor $Red
}

# Define which projects to include in build/pack
$FrameworkProjects = @(
    "src/FlexibleStrategyFramework.Abstractions/FlexibleStrategyFramework.Abstractions.csproj",
    "src/FlexibleStrategyFramework.Core/FlexibleStrategyFramework.Core.csproj",
    "src/FlexibleStrategyFramework.Extensions.DependencyInjection/FlexibleStrategyFramework.Extensions.DependencyInjection.csproj",
    "src/FlexibleStrategyFramework.Extensions.DynamicScripting/FlexibleStrategyFramework.Extensions.DynamicScripting.csproj",
    "src/FlexibleStrategyFramework.Extensions.Monitoring/FlexibleStrategyFramework.Extensions.Monitoring.csproj",
    "src/FlexibleStrategyFramework.Extensions.Storage.Json/FlexibleStrategyFramework.Extensions.Storage.Json.csproj",
    "src/FlexibleStrategyFramework.Extensions.Storage.Database/FlexibleStrategyFramework.Extensions.Storage.Database.csproj",
    "src/FlexibleStrategyFramework/FlexibleStrategyFramework.csproj"
)

# Source generators are not packable by default
$SourceGeneratorProjects = @(
    "src/FlexibleStrategyFramework.SourceGenerators/FlexibleStrategyFramework.SourceGenerators.csproj"
)

# Test projects
$TestProjects = @(
    "tests/FlexibleStrategyFramework.Core.Tests/FlexibleStrategyFramework.Core.Tests.csproj",
    "tests/FlexibleStrategyFramework.Extensions.Tests/FlexibleStrategyFramework.Extensions.Tests.csproj"
)

# Sample projects (only built if explicitly requested)
$SampleProjects = @(
    "samples/PaymentProcessor/PaymentProcessor.csproj",
    "samples/InvoiceValidator/InvoiceValidator.csproj",
    "samples/ReportGenerator/ReportGenerator.csproj",
    "samples/WorkflowEngine/WorkflowEngine.csproj",
    "samples/DynamicStrategies/DynamicStrategies.csproj"
)

# Clean
if ($Clean) {
    Write-Info "Cleaning..."
    
    # Clean framework projects
    foreach ($project in $FrameworkProjects) {
        if (Test-Path $project) {
            Write-Info "Cleaning $([System.IO.Path]::GetFileNameWithoutExtension($project))..."
            dotnet clean $project -c $Configuration
        }
    }
    
    # Clean test projects
    foreach ($project in $TestProjects) {
        if (Test-Path $project) {
            Write-Info "Cleaning $([System.IO.Path]::GetFileNameWithoutExtension($project))..."
            dotnet clean $project -c $Configuration
        }
    }
    
    Write-Success "Clean completed"
}

# Restore
Write-Info "Restoring packages..."
dotnet restore "FlexibleStrategyFramework.slnx"
if ($LASTEXITCODE -ne 0) {
    Write-Error "Restore failed"
    exit 1
}
Write-Success "Restore completed"

# Build Framework Projects
Write-Info "Building framework projects..."
foreach ($project in $FrameworkProjects) {
    if (Test-Path $project) {
        $projectName = [System.IO.Path]::GetFileNameWithoutExtension($project)
        Write-Info "Building $projectName..."
        dotnet build $project -c $Configuration --no-restore
        if ($LASTEXITCODE -ne 0) {
            Write-Error "Build failed for $projectName"
            exit 1
        }
    }
}

# Build Source Generators (if any)
foreach ($project in $SourceGeneratorProjects) {
    if (Test-Path $project) {
        $projectName = [System.IO.Path]::GetFileNameWithoutExtension($project)
        Write-Info "Building $projectName (source generator)..."
        dotnet build $project -c $Configuration --no-restore
        if ($LASTEXITCODE -ne 0) {
            Write-Warning "Build failed for source generator $projectName, but continuing..."
        }
    }
}

# Build Samples (if requested)
if ($IncludeSamples) {
    Write-Info "Building sample projects..."
    foreach ($project in $SampleProjects) {
        if (Test-Path $project) {
            $projectName = [System.IO.Path]::GetFileNameWithoutExtension($project)
            Write-Info "Building sample: $projectName..."
            dotnet build $project -c $Configuration --no-restore
            if ($LASTEXITCODE -ne 0) {
                Write-Warning "Build failed for sample $projectName, but continuing..."
            }
        }
    }
}

Write-Success "Build completed"

# Test
if ($Test -and -not $SkipTests) {
    Write-Info "Running tests..."
    
    $testFailed = $false
    
    foreach ($project in $TestProjects) {
        if (Test-Path $project) {
            $projectName = [System.IO.Path]::GetFileNameWithoutExtension($project)
            Write-Info "Running tests for $projectName..."
            dotnet test $project -c $Configuration --no-build --verbosity minimal
            if ($LASTEXITCODE -ne 0) {
                Write-Error "Tests failed for $projectName"
                $testFailed = $true
            }
        }
    }
    
    if ($testFailed) {
        Write-Error "Tests failed"
        exit 1
    }
    
    Write-Success "Tests completed"
}

# Pack
if ($Pack) {
    Write-Info "Creating packages..."
    
    # Create output directory
    $outputDir = ".\artifacts"
    if (Test-Path $outputDir) {
        Remove-Item $outputDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
    
    # Pack only framework projects (excluding source generators and samples)
    $packableProjects = $FrameworkProjects | Where-Object {
        # Exclude projects that should not be packed
        $_ -notmatch "SourceGenerators" -and
        $_ -notmatch "Tests" -and
        $_ -notmatch "Samples"
    }
    
    foreach ($project in $packableProjects) {
        if (Test-Path $project) {
            $projectName = [System.IO.Path]::GetFileNameWithoutExtension($project)
            Write-Info "Packing $projectName..."
            
            # Remove PackageIcon if it causes issues
            dotnet pack $project -c $Configuration --no-build --output $outputDir /p:PackageIcon=
            
            if ($LASTEXITCODE -ne 0) {
                Write-Error "Pack failed for $projectName"
                exit 1
            }
        }
    }
    
    Write-Success "Pack completed. Packages in $outputDir"
    
    # Show created packages
    $packages = Get-ChildItem -Path $outputDir -Filter "*.nupkg" | Sort-Object Name
    Write-Info "Created packages:"
    foreach ($package in $packages) {
        $sizeKB = [math]::Round($package.Length / 1KB, 2)
        Write-Info "  📦 $($package.Name) ($sizeKB KB)"
    }
    
    # Show package summary
    Write-Info "`nPackage Summary:"
    Write-Info "---------------"
    foreach ($package in $packages) {
        $packageName = $package.Name -replace '\.nupkg$', ''
        Write-Info "  $packageName"
    }
}

# Publish
if ($Publish) {
    if (-not $ApiKey) {
        Write-Error "API key is required for publishing"
        exit 1
    }
    
    Write-Info "Publishing to NuGet..."
    
    if (-not (Test-Path ".\artifacts")) {
        Write-Error "No artifacts found. Run with -Pack first."
        exit 1
    }
    
    $nupkgFiles = Get-ChildItem -Path ".\artifacts" -Filter "*.nupkg" -Recurse
    
    if ($nupkgFiles.Count -eq 0) {
        Write-Error "No packages found to publish"
        exit 1
    }
    
    foreach ($nupkg in $nupkgFiles) {
        Write-Info "Publishing $($nupkg.Name)..."
        
        # Publish with retry logic
        $maxRetries = 3
        $retryCount = 0
        $published = $false
        
        while (-not $published -and $retryCount -lt $maxRetries) {
            try {
                dotnet nuget push $nupkg.FullName `
                    --api-key $ApiKey `
                    --source https://api.nuget.org/v3/index.json `
                    --skip-duplicate
                
                if ($LASTEXITCODE -eq 0) {
                    $published = $true
                    Write-Success "Published $($nupkg.Name)"
                } else {
                    $retryCount++
                    if ($retryCount -lt $maxRetries) {
                        Write-Warning "Publish failed for $($nupkg.Name), retrying ($retryCount/$maxRetries)..."
                        Start-Sleep -Seconds 5
                    }
                }
            }
            catch {
                $retryCount++
                if ($retryCount -lt $maxRetries) {
                    Write-Warning "Publish failed for $($nupkg.Name), retrying ($retryCount/$maxRetries)..."
                    Start-Sleep -Seconds 5
                }
            }
        }
        
        if (-not $published) {
            Write-Error "Failed to publish $($nupkg.Name) after $maxRetries attempts"
            exit 1
        }
    }
    
    Write-Success "Publish completed"
}

Write-Success "Build script completed successfully"

# Show next steps
if ($Pack) {
    Write-Info "`n📦 Packages available in: $outputDir"
    Write-Info "To install locally:"
    Write-Info "  dotnet add package FlexibleStrategyFramework --source $outputDir"
}

if ($Publish) {
    Write-Info "`n🚀 Packages published to NuGet.org"
    Write-Info "They will be available after indexing (usually 5-10 minutes)"
}