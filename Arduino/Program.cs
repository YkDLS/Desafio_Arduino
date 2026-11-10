using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Arduino
{
    static class Program
    {
        /// <summary>
        /// Ponto de entrada principal para o aplicativo.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Application.Run(new ArduinoIHM());
            }
            catch (Exception erro)
            {
                MessageBox.Show("Não foi possível iniciar a automação.\n\n" + erro.Message,
                    "Erro ao iniciar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
