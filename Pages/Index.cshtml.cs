using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.SignalR;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;

namespace NuGetDevopsPushTool.Pages
{
    [IgnoreAntiforgeryToken]
    public class IndexModel : PageModel
    {
        private readonly IHubContext<PushHub> _hubContext;

        // Non-bound properties - we'll read from Request.Form directly
        public string Status { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty;

        public IndexModel(IHubContext<PushHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // Read values directly from form
            var form = Request.Form;
            string source = form.TryGetValue("Source", out var s) ? s.ToString().Trim() : "";
            string username = form.TryGetValue("Username", out var u) ? u.ToString().Trim() : "";
            string password = form.TryGetValue("Password", out var p) ? p.ToString().Trim() : "";
            string packageFolder = form.TryGetValue("PackageFolder", out var pkg) ? pkg.ToString().Trim().Trim('"') : "";
            bool recursive = form.TryGetValue("Recursive", out var rec) &&
                             (rec == "on" || rec == "true" || rec == "True");
            string timeoutStr = form.TryGetValue("Timeout", out var t) ? t.ToString() : "300";

            // Validate required fields
            if (string.IsNullOrWhiteSpace(source))
            {
                await _hubContext.Clients.All.SendAsync("ReceiveUpdate", "❌ Error: Source URL is required!");
                Status = "Source URL is required";
                return Page();
            }
            if (string.IsNullOrWhiteSpace(password))
            {
                await _hubContext.Clients.All.SendAsync("ReceiveUpdate", "❌ Error: API Key / Token is required!");
                Status = "API Key is required";
                return Page();
            }

            // Resolve the folder into a concrete list of .nupkg files (pushed one by one,
            // sorted by name). A single .nupkg file path is also accepted for convenience.
            if (string.IsNullOrWhiteSpace(packageFolder))
            {
                await _hubContext.Clients.All.SendAsync("ReceiveUpdate", "❌ Error: Package folder is required!");
                Status = "Package folder is required";
                return Page();
            }

            var packageFiles = new List<string>();
            if (Directory.Exists(packageFolder))
            {
                var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                packageFiles = Directory.GetFiles(packageFolder, "*.nupkg", option)
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            else if (System.IO.File.Exists(packageFolder) &&
                     packageFolder.EndsWith(".nupkg", StringComparison.OrdinalIgnoreCase))
            {
                packageFiles.Add(packageFolder);
            }
            else
            {
                await _hubContext.Clients.All.SendAsync("ReceiveUpdate", $"❌ Error: Folder not found: {packageFolder}");
                Status = "Folder not found";
                return Page();
            }

            if (packageFiles.Count == 0)
            {
                await _hubContext.Clients.All.SendAsync("ReceiveUpdate",
                    $"❌ Error: No .nupkg files found in {packageFolder}{(recursive ? " (including subfolders)" : "")}.");
                Status = "No .nupkg files found";
                return Page();
            }

            int timeout = 300;
            int.TryParse(timeoutStr, out timeout);

            await _hubContext.Clients.All.SendAsync("ReceiveUpdate",
                $"Preparing to push {packageFiles.Count} package(s) to {source}...");

            // Keep nuget.exe in its own folder. NuGet.exe (a .NET Framework tool) probes every
            // .dll next to it for command extensions; placing it beside this app's .NET 8
            // assemblies makes it throw "Could not load type 'System.Object' from
            // System.Private.CoreLib, Version=8.0.0.0". An isolated folder avoids that.
            string nugetDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "nuget-tool");
            Directory.CreateDirectory(nugetDir);
            string nugetPath = Path.Combine(nugetDir, "nuget.exe");

            // Prepare config paths so we can always clean up afterwards
            string configDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "nuget-config");
            string configPath = Path.Combine(configDir, "nuget.config");

            int succeeded = 0;
            int failed = 0;
            var resultBuilder = new StringBuilder();

            try
            {
                // Download nuget.exe once (reuse if already present this run)
                await _hubContext.Clients.All.SendAsync("ReceiveUpdate", "Downloading latest NuGet.exe...");
                using (HttpClient client = new HttpClient())
                {
                    byte[] data = await client.GetByteArrayAsync("https://dist.nuget.org/win-x86-commandline/latest/nuget.exe");
                    await System.IO.File.WriteAllBytesAsync(nugetPath, data);
                    await _hubContext.Clients.All.SendAsync("ReceiveUpdate", "NuGet.exe downloaded successfully.");
                }

                // Create the credentialed NuGet.config once for all packages
                Directory.CreateDirectory(configDir);
                string configContent = $@"<?xml version=""1.0"" encoding=""utf-8""?>
<configuration>
  <packageSources>
    <add key=""AzureDevOps"" value=""{source}"" />
  </packageSources>
  <packageSourceCredentials>
    <AzureDevOps>
      <add key=""Username"" value=""{username}"" />
      <add key=""ClearTextPassword"" value=""{password}"" />
    </AzureDevOps>
  </packageSourceCredentials>
</configuration>";
                await System.IO.File.WriteAllTextAsync(configPath, configContent);
                await _hubContext.Clients.All.SendAsync("ReceiveUpdate", "NuGet config created with credentials.");

                // Push each package in turn
                for (int i = 0; i < packageFiles.Count; i++)
                {
                    string packagePath = packageFiles[i];
                    string fileName = Path.GetFileName(packagePath);
                    await _hubContext.Clients.All.SendAsync("ReceiveUpdate",
                        $"─── [{i + 1}/{packageFiles.Count}] Pushing {fileName} ───");

                    string args = $"push \"{packagePath}\" -ApiKey AzureDevOps -Source \"{source}\" -ConfigFile \"{configPath}\" -Timeout {timeout} -Verbosity detailed";

                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = nugetPath,
                        Arguments = args,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    using (Process process = Process.Start(psi)!)
                    {
                        // Stream output line by line
                        Task readOutputTask = Task.Run(async () =>
                        {
                            string? line;
                            while ((line = await process.StandardOutput.ReadLineAsync()) != null)
                            {
                                await _hubContext.Clients.All.SendAsync("ReceiveUpdate", line);
                            }
                        });

                        string error = await process.StandardError.ReadToEndAsync();
                        await process.WaitForExitAsync();
                        await readOutputTask;

                        if (process.ExitCode == 0)
                        {
                            succeeded++;
                            await _hubContext.Clients.All.SendAsync("ReceiveUpdate", $"✓ {fileName} pushed successfully.");
                        }
                        else
                        {
                            failed++;
                            await _hubContext.Clients.All.SendAsync("ReceiveUpdate", $"✗ {fileName} failed: {error}");
                            resultBuilder.AppendLine($"{fileName}: {error}".Trim());
                        }
                    }
                }

                Status = $"Done — {succeeded} succeeded, {failed} failed (of {packageFiles.Count}).";
                Result = failed > 0 ? resultBuilder.ToString() : "All packages pushed successfully!";
                await _hubContext.Clients.All.SendAsync("ReceiveUpdate",
                    $"✓ Finished: {succeeded} succeeded, {failed} failed.");
            }
            catch (Exception ex)
            {
                Status = $"Error: {ex.Message}";
                await _hubContext.Clients.All.SendAsync("ReceiveUpdate", $"Error: {ex.Message}");
            }
            finally
            {
                try
                {
                    // Remove generated config and directory to avoid persisting credentials
                    if (System.IO.File.Exists(configPath))
                    {
                        System.IO.File.Delete(configPath);
                        await _hubContext.Clients.All.SendAsync("ReceiveUpdate", "NuGet config removed from disk.");
                    }

                    if (Directory.Exists(configDir))
                    {
                        Directory.Delete(configDir, true);
                    }
                }
                catch { }

                // Clear any in-memory sensitive values
                username = string.Empty;
                password = string.Empty;

                // Notify clients that the run finished (re-enable the button on the client)
                try { await _hubContext.Clients.All.SendAsync("RunFinished"); } catch { }
            }

            return Page();
        }
    }
}
