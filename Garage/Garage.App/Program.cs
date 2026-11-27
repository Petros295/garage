using System;
using System.Windows.Forms;
using Garage.Data;

namespace Garage.App
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            GarageDbContext.EnsureInitialized();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LoginForm());
        }
    }
}
