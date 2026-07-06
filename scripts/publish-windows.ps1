# Publish a self-contained Windows build
$projectRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Definition)
$project = "$projectRoot\NuGet-Devops-Push-Tool.csproj"
$configuration = "Release"
$output = "$projectRoot\publish\windows"

Write-Host "Publishing self-contained Windows (win-x64) build..."

dotnet publish $project -c $configuration -r win-x64 --self-contained true -o $output

if ($LASTEXITCODE -eq 0) {
    Write-Host "Published to $output"
} else {
    Write-Error "Publish failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}
