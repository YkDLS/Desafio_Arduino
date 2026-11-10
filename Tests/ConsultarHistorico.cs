using System;
using Arduino;

internal static class ConsultarHistorico
{
    private static void Main(string[] args)
    {
        using (var banco = new SQLiteLog(args[0]))
        {
            foreach (Registro linha in banco.ListarRecentes())
                Console.WriteLine(linha.DataHora + " LED " + linha.Dispositivo + " " + linha.Acao);
        }
    }
}
