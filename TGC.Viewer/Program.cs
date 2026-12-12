using System;
using System.Windows.Forms;
using TGC.Viewer.UI;

namespace TGC.Viewer
{
    public static class Program
    {
        /// <summary>
        ///     Punto de entrada principal para la aplicación.
        /// </summary>
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var form = new ViewerForm();

            //TGC.Viewer.exe --example <categoria> <nombre> abre ese ejemplo en vez del ejemplo por defecto.
            if (args.Length == 3 && args[0] == "--example")
            {
                form.StartExampleCategory = args[1];
                form.StartExampleName = args[2];
            }

            Application.Run(form);
        }
    }
}