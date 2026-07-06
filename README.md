# NuGet-Devops-Push-Tool

An ASP.NET Core web application for pushing NuGet packages to Azure DevOps feeds with an easy-to-use web interface.

## Prerequisites

- .NET 8 SDK
- Internet connection (for downloading latest NuGet.exe)

## Usage

Run the web application:

```bash
dotnet run
```

Open your browser and navigate to `http://localhost:5000`.

Fill in the form with:
- **Source URL**: The Azure DevOps NuGet feed URL (e.g., https://pkgs.dev.azure.com/client-group/devops_projectname/_packaging/D365FO-Pipelines/nuget/v3/index.json)
- **Username**: Your Azure DevOps username or service account name
- **Password (Token)**: Your Personal Access Token (PAT) or service account password
- **Package Path**: Path to the .nupkg file to push
- **Timeout**: Timeout in seconds (default 300)

Click "Push Package" to upload the NuGet package.

## Features

- Automatic download of the latest NuGet.exe on each run
- Web-based interface accessible from any browser
- Secure credential input for Azure DevOps authentication
- Real-time status updates during the push process
- Bootstrap-styled responsive UI
- Username: Username for authentication (default: "user")
- Password (Token): Your personal access token for Azure DevOps (masked for security)
- Package Path: Path to the .nupkg file to push
- Timeout: Timeout in seconds (default 300)

Click "Push Package" to upload the NuGet package. The application will automatically download the latest version of NuGet.exe from https://dist.nuget.org/win-x86-commandline/latest/nuget.exe before pushing.

Example command equivalent:
```bash
nuget.exe push -Source "https://pkgs.dev.azure.com/client-group/devops_projectname/_packaging/D365FO-Pipelines/nuget/v3/index.json" -Username "user" -Password "personal devops Token" .\packages\Microsoft.Dynamics.AX.Application2.DevALM.BuildXpp.nupkg -Timeout 3000
```

## Building

```bash
dotnet build
```

## Build & Publish

- **Windows (self-contained exe):** produces a self-contained Windows publish you can run without installing .NET.

```powershell
.
# from project root
powershell -File .\scripts\publish-windows.ps1
```

- **Web (deployable output):** produces a publish folder you can deploy to a server or container that supports ASP.NET Core.

```powershell
# from project root
powershell -File .\scripts\publish-web.ps1
```

Notes:
- The web publish is framework-dependent (requires a compatible .NET runtime on the host). For a fully portable deployment consider containerizing the `publish/web` folder with a small Dockerfile.
- The Windows publish produces a self-contained build for `win-x64`.

## Installer (Windows)

To create a Windows installer (EXE) you can use Inno Setup. A sample Inno Setup script is provided at [installer/nuget-push-installer.iss](installer/nuget-push-installer.iss#L1-L200).

Steps:

1. Publish the self-contained Windows build:

```powershell
powershell -File .\scripts\publish-windows.ps1
```

2. Install Inno Setup (https://jrsoftware.org/) and compile the installer using the Inno compiler (`ISCC.exe`):

```powershell
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\nuget-push-installer.iss
```

Or use the helper script to publish and (if Inno is installed) compile automatically:

```powershell
powershell -File .\scripts\build-installer-inno.ps1
```

The compiled installer will be produced by Inno Setup in the `Output` folder configured by Inno (see the Inno Setup output in the compiler log).

## Contributing

Please read CONTRIBUTING.md for details on our code of conduct and the process for submitting pull requests.

## License

This project is licensed under the MIT License - see the LICENSE file for details.
