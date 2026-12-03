using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace ProjectOLDR
{
    internal static class Program
    {
        private const string ApplicationFolderName = "Nexoz";
        private const string ExecutableName = "ProjectOLDR.exe";

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                string currentExecutable = Environment.ProcessPath;

                if (string.IsNullOrWhiteSpace(currentExecutable))
                {
                    throw new InvalidOperationException("The application executable path could not be determined.");
                }

                currentExecutable = Path.GetFullPath(currentExecutable);

                string applicationData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string installationFolder = Path.Combine(applicationData, ApplicationFolderName);
                string installedExecutable = Path.Combine(installationFolder, ExecutableName);

                if (!string.Equals(currentExecutable, installedExecutable, StringComparison.OrdinalIgnoreCase))
                {
                    InstallAndRestart(currentExecutable, installationFolder, installedExecutable);
                    return;
                }

                ProjectOLDR.Wpf.AppHost.Run();
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    exception.ToString(),
                    "Project OLDR - Startup Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static void InstallAndRestart(string sourceExecutable, string installationFolder, string destinationExecutable)
        {
            Directory.CreateDirectory(installationFolder);
            StopRunningInstances(destinationExecutable);
            File.Copy(sourceExecutable, destinationExecutable, true);

            CreateDesktopShortcut(destinationExecutable);

            Process.Start(new ProcessStartInfo
            {
                FileName = destinationExecutable,
                WorkingDirectory = installationFolder,
                UseShellExecute = true
            });
        }

        private static void StopRunningInstances(string executablePath)
        {
            string processName = Path.GetFileNameWithoutExtension(executablePath);
            int currentId = Process.GetCurrentProcess().Id;

            foreach (Process process in Process.GetProcessesByName(processName))
            {
                try
                {
                    if (process.Id == currentId) continue;

                    string path = process.MainModule.FileName;
                    if (!string.Equals(path, executablePath, StringComparison.OrdinalIgnoreCase)) continue;

                    process.Kill();
                    process.WaitForExit(5000);
                }
                catch
                {
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

        private static void CreateDesktopShortcut(string targetExecutable)
        {
            string desktopFolder = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string shortcutPath = Path.Combine(desktopFolder, "Project OLDR.lnk");
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");

            if (shellType == null)
            {
                return;
            }

            dynamic shell = Activator.CreateInstance(shellType);
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            shortcut.TargetPath = targetExecutable;
            shortcut.WorkingDirectory = Path.GetDirectoryName(targetExecutable);
            shortcut.Description = "Project OLDR Launcher";
            shortcut.IconLocation = targetExecutable + ",0";
            shortcut.Save();
        }
    }
}
