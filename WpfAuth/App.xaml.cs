using System.Windows;

namespace WpfAuth
{
    public partial class App : Application
    {
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            DatabaseHelper.Initialize();
            new AuthWindow().Show();
        }
    }
}
