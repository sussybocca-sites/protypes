using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Windows.Forms;
using HelpCleaner.Dashboard; // The DashboardForm namespace

namespace HelpCleaner
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (!IsAdministrator())
            {
                MessageBox.Show("Please run HelpCleaner as Administrator to install properly.",
                    "Admin Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string defaultPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                "HelpCleaner");

            string installPath = PromptForInstallPath(defaultPath);
            if (string.IsNullOrEmpty(installPath)) return;

            try
            {
                Directory.CreateDirectory(installPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to create folder:\n{ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Copy itself to the install folder as HelpCleaner.exe
            string currentExe = Process.GetCurrentProcess().MainModule!.FileName!;
            string targetExe = Path.Combine(installPath, "HelpCleaner.exe");

            try
            {
                File.Copy(currentExe, targetExe, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to copy executable:\n{ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Create shortcut on desktop
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string shortcut = Path.Combine(desktop, "HelpCleaner.lnk");

                Type shellType = Type.GetTypeFromProgID("WScript.Shell")!;
                dynamic shell = Activator.CreateInstance(shellType);
                var lnk = shell.CreateShortcut(shortcut);
                lnk.TargetPath = targetExe;
                lnk.WorkingDirectory = installPath;
                lnk.Description = "Launch HelpCleaner Dashboard";
                lnk.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to create shortcut:\n{ex.Message}",
                    "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            // Notify and launch the dashboard UI directly
            MessageBox.Show("HelpCleaner installed successfully!\nA desktop shortcut has been created.",
                "Installed", MessageBoxButtons.OK, MessageBoxIcon.Information);

            try
            {
                Application.Run(new DashboardForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to start dashboard:\n{ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static bool IsAdministrator()
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }

        private static string PromptForInstallPath(string defaultPath)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Select installation folder for HelpCleaner",
                SelectedPath = defaultPath,
                ShowNewFolderButton = true
            };
            return dialog.ShowDialog() == DialogResult.OK ? dialog.SelectedPath : null;
        }
    }
}
