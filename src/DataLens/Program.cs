using System;
using System.Windows;

namespace DataLens
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                var app = new Application();
                var window = new MainWindow();
                if (args.Length == 1)
                    window.Loaded += (sender, eventArgs) => window.Load(args[0]);
                return app.Run(window);
            }
            catch (Exception error)
            {
                MessageBox.Show(error.Message, "DataLens");
                return 1;
            }
        }
    }
}
