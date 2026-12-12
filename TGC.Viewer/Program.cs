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
            LoadArguments(form, args);
            Application.Run(form);
        }

        /// <summary>
        ///     Configura el viewer con los argumentos de ejecucion.
        /// </summary>
        private static void LoadArguments(ViewerForm form, string[] args)
        {
            if (args.Length == 3 && args[0] == "--example")
            {
                form.StartExampleCategory = args[1];
                form.StartExampleName = args[2];
            }
        }
    }
}