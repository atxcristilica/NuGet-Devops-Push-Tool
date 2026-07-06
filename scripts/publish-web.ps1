# Publish a web (framework-dependent) build to `publish/web`
$projectRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Definition)
$project = "$projectRoot\NuGet-Devops-Push-Tool.csproj"
$configuration = "Release"
$output = "$projectRoot\publish\web"

Write-Host "Publishing web (framework-dependent) build..."

dotnet publish $project -c $configuration -o $output

if ($LASTEXITCODE -eq 0) {
    Write-Host "Published to $output"
} else {
    Write-Error "Publish failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}
