using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace VRKanojoNoVR
{
    public class MainForm : Form
    {
        private TextBox txtPath;
        private TextBox txtLog;

        public MainForm()
        {
            Text = "VR Kanojo NoVR Installer  -  desktop mouse/keyboard mode";
            ClientSize = new Size(760, 540);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            var lblPath = new Label { Text = "Game folder:", Left = 12, Top = 14, Width = 84 };
            txtPath = new TextBox { Left = 100, Top = 11, Width = 520 };

            var btnBrowse = new Button { Text = "Browse...", Left = 628, Top = 9, Width = 112 };
            btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new FolderBrowserDialog())
                {
                    dlg.Description = "Select the folder that contains " + InstallerCore.GameExe;
                    if (dlg.ShowDialog() == DialogResult.OK) txtPath.Text = dlg.SelectedPath;
                }
            };

            var btnDetect = new Button { Text = "Auto-detect", Left = 100, Top = 44, Width = 112 };
            btnDetect.Click += (s, e) =>
            {
                string dir = InstallerCore.FindGameDir();
                if (dir == null) { Log("Could not detect the game."); return; }
                txtPath.Text = dir;
                Log("Detected: " + dir);
            };

            var btnInstall = new Button { Text = "Install", Left = 224, Top = 44, Width = 112 };
            btnInstall.Click += (s, e) => Run(true);

            var btnUninstall = new Button { Text = "Uninstall", Left = 348, Top = 44, Width = 112 };
            btnUninstall.Click += (s, e) => Run(false);

            var btnGetGame = new Button { Text = "Get game (Steam)", Left = 472, Top = 44, Width = 128 };
            btnGetGame.Click += (s, e) =>
            {
                try
                {
                    Process.Start("steam://install/" + InstallerCore.AppId);
                    Log("Steam install page opened. The game is free; let Steam finish downloading, then press Install.");
                }
                catch (Exception ex) { Log("Could not open Steam: " + ex.Message); }
            };

            txtLog = new TextBox
            {
                Left = 12,
                Top = 84,
                Width = 728,
                Height = 440,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 9f),
                BackColor = Color.FromArgb(24, 24, 24),
                ForeColor = Color.Gainsboro
            };

            Controls.Add(lblPath);
            Controls.Add(txtPath);
            Controls.Add(btnBrowse);
            Controls.Add(btnDetect);
            Controls.Add(btnInstall);
            Controls.Add(btnUninstall);
            Controls.Add(btnGetGame);
            Controls.Add(txtLog);

            Shown += (s, e) =>
            {
                Log("VR Kanojo NoVR installer");
                Log("Target: VR Benchmark Kanojo (Steam AppID " + InstallerCore.AppId + ")");
                Log("");
                string detected = InstallerCore.FindGameDir();
                if (detected != null)
                {
                    txtPath.Text = detected;
                    Log("Detected game folder: " + detected);
                }
                else Log("Game folder not found. Use Browse...");
                Log("");
                Log("Install  : patch Assembly-CSharp.dll + drop VRKHelper.dll (backup kept)");
                Log("Uninstall: restore the original Assembly-CSharp.dll");
                Log("");
                Log("Keys after install: WASD move / Space-Shift up-down / Q-E turn / H hand / F1 settings");
            };
        }

        private void Log(string message)
        {
            if (txtLog.InvokeRequired) { txtLog.BeginInvoke(new Action<string>(Log), message); return; }
            txtLog.AppendText(message + Environment.NewLine);
        }

        private void Run(bool install)
        {
            try
            {
                string gameDir = txtPath.Text.Trim();
                if (!InstallerCore.Validate(gameDir, Log)) return;

                if (Process.GetProcessesByName(Path.GetFileNameWithoutExtension(InstallerCore.GameExe)).Length > 0)
                {
                    Log("ERROR: the game is running. Close it first.");
                    return;
                }

                if (install) InstallerCore.Install(gameDir, Log);
                else InstallerCore.Uninstall(gameDir, Log);

                Log("");
                Log(install ? "DONE. Start the game normally." : "DONE. Game restored to original state.");
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex.Message);
            }
        }
    }
}

