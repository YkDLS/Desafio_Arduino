using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Arduino;

internal static class VerificarWokwi
{
    private static bool Contem(List<byte> dados, byte[] trecho)
    {
        for (int i = 0; i <= dados.Count - trecho.Length; i++)
        {
            int j = 0;
            while (j < trecho.Length && dados[i + j] == trecho[j]) j++;
            if (j == trecho.Length) return true;
        }
        return false;
    }

    private static void Main()
    {
        var servidor = new TcpListener(IPAddress.Loopback, 0);
        servidor.Start();
        int porta = ((IPEndPoint)servidor.LocalEndpoint).Port;
        var recebido = new List<byte>();
        Exception falha = null;
        var concluido = new ManualResetEvent(false);
        var thread = new Thread(delegate()
        {
            try
            {
                using (TcpClient cliente = servidor.AcceptTcpClient())
                {
                    NetworkStream fluxo = cliente.GetStream();
                    fluxo.ReadTimeout = 3000;
                    byte[] negociacao = { 255, 253, 44, 255, 251, 44 };
                    fluxo.Write(negociacao, 0, negociacao.Length);
                    while (!Contem(recebido, new byte[] { 51, 58, 49, 10 }) ||
                           !Contem(recebido, new byte[] { 255, 250, 44, 1, 0, 0, 37, 128, 255, 240 }))
                    {
                        int valor = fluxo.ReadByte();
                        if (valor < 0) throw new Exception("Conexão encerrada antes do comando.");
                        recebido.Add((byte)valor);
                    }
                }
            }
            catch (Exception erro) { falha = erro; }
            finally { concluido.Set(); }
        });
        thread.IsBackground = true;
        thread.Start();
        using (var cliente = new WokwiTcp())
        {
            cliente.Open("127.0.0.1", porta);
            cliente.WriteLine("3:1");
            if (!concluido.WaitOne(4000)) throw new Exception("Tempo esgotado na comunicação TCP.");
        }
        servidor.Stop();
        if (falha != null) throw falha;
        Console.WriteLine("OK: comando e configuração RFC2217 transmitidos.");
    }
}
