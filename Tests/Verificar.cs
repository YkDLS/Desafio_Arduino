using System;
using System.IO;
using Arduino;

internal static class Verificar
{
    private static void Main(string[] args)
    {
        if (args.Length != 1) throw new ArgumentException("Informe o caminho de um banco temporário.");
        var controle = new ArduinoBLL();
        for (int i = 1; i <= 8; i++) controle.Definir(i, true);
        if (controle.MostrarBits() != "11111111") throw new Exception("Falha ao ligar os oito bits.");
        controle.Definir(3, false);
        if (controle.MostrarBits() != "11111011" || controle.EstaLigado(3))
            throw new Exception("Falha ao desligar o LED 3.");

        using (var banco = new SQLiteLog(args[0]))
        {
            banco.Registrar(1, true);
            banco.Registrar(8, false);
            var linhas = banco.ListarRecentes();
            if (linhas.Count != 2 || linhas[0].Dispositivo != 8 || linhas[0].Acao != "Desligar" ||
                linhas[1].Dispositivo != 1 || linhas[1].Acao != "Ligar" ||
                string.IsNullOrEmpty(linhas[0].DataHora))
                throw new Exception("Falha no registro ou leitura do SQLite.");
        }
        using (var banco = new SQLiteLog(args[0]))
        {
            if (banco.ListarRecentes().Count != 2) throw new Exception("Os registros não persistiram.");
        }
        Console.WriteLine("OK: oito bits e persistência SQLite.");
    }
}
