using System;
using System.Windows.Forms;

namespace PASPAS
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (MeshraniumIpc.IsEnabled())
                MeshraniumIpc.StartPipeServer();
            Application.ApplicationExit += (_, __) => MeshraniumIpc.StopPipeServer();
            Application.Run(new Main());
        }
    }
}