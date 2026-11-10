using System;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Arduino;

internal static class VerificarFluxoWokwi
{
    private static T Campo<T>(object alvo, string nome) where T : class
    {
        return (T)alvo.GetType().GetField(nome, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(alvo);
    }

    [STAThread]
    private static void Main()
    {
        var servidor = new TcpListener(IPAddress.Loopback, 4000);
        servidor.Start();
        var dados = new StringBuilder();
        var fim = new ManualResetEvent(false);
        Exception falha = null;
        var thread = new Thread(delegate()
        {
            try
            {
                using (TcpClient cliente = servidor.AcceptTcpClient())
                {
                    NetworkStream fluxo = cliente.GetStream();
                    byte[] pacote = new byte[256];
                    int lidos;
                    while ((lidos = fluxo.Read(pacote, 0, pacote.Length)) > 0)
                        dados.Append(Encoding.ASCII.GetString(pacote, 0, lidos));
                }
            }
            catch (Exception erro) { falha = erro; }
            finally { fim.Set(); }
        });
        thread.IsBackground = true;
        thread.Start();

        Application.EnableVisualStyles();
        using (var janela = new ArduinoIHM())
        {
            janela.Show();
            Application.DoEvents();
            var portas = Campo<ComboBox>(janela, "portas");
            portas.SelectedItem = "Wokwi online (VS Code)";
            Campo<Button>(janela, "conectar").PerformClick();
            janela.GetType().GetMethod("InicializarSaidas", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(janela, new object[] { janela, EventArgs.Empty });
            var botoes = Campo<Button[]>(janela, "botoes");
            botoes[0].PerformClick();
            botoes[7].PerformClick();
            Campo<Button>(janela, "desligarTodos").PerformClick();
            using (var banco = new SQLiteLog(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "automacao.db")))
            {
                var linhas = banco.ListarRecentes();
                if (linhas.Count < 12 || linhas[0].Acao != "Desligar" || linhas[0].Dispositivo != 8)
                    throw new Exception("As ações da interface não foram persistidas.");
            }
            janela.Close();
        }
        if (!fim.WaitOne(2000)) throw new Exception("A conexão TCP não encerrou.");
        servidor.Stop();
        if (falha != null) throw falha;
        string texto = dados.ToString();
        if (!texto.Contains("1:1\n") || !texto.Contains("8:1\n") ||
            !texto.Contains("1:0\n") || !texto.Contains("8:0\n"))
            throw new Exception("Os comandos dos oito LEDs não chegaram à porta TCP.");
        Console.WriteLine("OK: interface, serial TCP e SQLite integrados.");
    }
}
