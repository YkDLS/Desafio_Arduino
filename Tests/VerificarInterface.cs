using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Arduino;

internal static class VerificarInterface
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        using (var janela = new ArduinoIHM())
        {
            janela.Show();
            Application.DoEvents();
            if (janela.Text != "Automação de 8 LEDs" || janela.Controls.Count == 0)
                throw new Exception("A interface não foi inicializada.");
            if (args.Length == 1)
            {
                using (var imagem = new Bitmap(janela.Width, janela.Height))
                {
                    janela.DrawToBitmap(imagem, new Rectangle(0, 0, janela.Width, janela.Height));
                    imagem.Save(args[0]);
                }
            }
            janela.Close();
        }
        if (!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "automacao.db")))
            throw new Exception("O banco SQLite não foi criado no início do aplicativo.");
        Console.WriteLine("OK: janela inicializada e banco SQLite criado.");
    }
}
