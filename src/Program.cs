using System;
using System.Windows;
using System.Windows.Threading;

namespace GamePriceCompare
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application app = new Application();
            app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
            {
                MessageBox.Show(
                    "An unexpected error occurred:\n\n" + e.Exception.Message,
                    "Game Price Compare",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                e.Handled = true;
            };

            MainWindow window = new MainWindow();
            app.Run(window);
        }
    }
}
