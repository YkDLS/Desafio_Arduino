using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Arduino
{
    // Exibe, em outra janela do navegador, os LEDs controlados pela interface C#.
    // Esta é uma simulação visual, independente do firmware Arduino.
    internal sealed class SimuladorWeb : IDisposable
    {
        private readonly TcpListener servidor;
        private readonly Thread thread;
        private readonly byte[] pagina;
        private volatile bool aberto;
        private volatile int estado;

        public int Porta { get; private set; }
        public bool IsOpen { get { return aberto; } }
        public string Endereco { get { return "http://127.0.0.1:" + Porta + "/"; } }

        public SimuladorWeb(string caminhoPagina)
        {
            pagina = Encoding.UTF8.GetBytes(File.ReadAllText(caminhoPagina, Encoding.UTF8));
            servidor = new TcpListener(IPAddress.Loopback, 0);
            servidor.Start();
            Porta = ((IPEndPoint)servidor.LocalEndpoint).Port;
            aberto = true;
            thread = new Thread(Atender) { IsBackground = true, Name = "Simulador de LEDs" };
            thread.Start();
        }

        public void AtualizarEstado(int novoEstado)
        {
            if (!aberto) throw new InvalidOperationException("O simulador visual não está ativo.");
            if (novoEstado < 0 || novoEstado > 255) throw new ArgumentOutOfRangeException("novoEstado");
            estado = novoEstado;
        }

        private void Atender()
        {
            while (aberto)
            {
                try
                {
                    using (TcpClient cliente = servidor.AcceptTcpClient())
                    {
                        cliente.ReceiveTimeout = 1500;
                        cliente.SendTimeout = 1500;
                        AtenderCliente(cliente);
                    }
                }
                catch (SocketException) { if (!aberto) break; }
                catch (IOException) { }
                catch (ObjectDisposedException) { if (!aberto) break; }
            }
        }

        private void AtenderCliente(TcpClient cliente)
        {
            NetworkStream fluxo = cliente.GetStream();
            var requisicao = new MemoryStream();
            int ultimo1 = 0, ultimo2 = 0, ultimo3 = 0;
            for (int i = 0; i < 8192; i++)
            {
                int atual = fluxo.ReadByte();
                if (atual < 0) return;
                requisicao.WriteByte((byte)atual);
                if (ultimo3 == '\r' && ultimo2 == '\n' && ultimo1 == '\r' && atual == '\n') break;
                ultimo3 = ultimo2; ultimo2 = ultimo1; ultimo1 = atual;
            }
            string linha = Encoding.ASCII.GetString(requisicao.ToArray());
            byte[] corpo;
            string tipo;
            string codigo;
            if (linha.StartsWith("GET /estado ", StringComparison.Ordinal))
            {
                corpo = Encoding.ASCII.GetBytes("{\"estado\":" + estado + "}");
                tipo = "application/json; charset=utf-8";
                codigo = "200 OK";
            }
            else if (linha.StartsWith("GET / ", StringComparison.Ordinal))
            {
                corpo = pagina;
                tipo = "text/html; charset=utf-8";
                codigo = "200 OK";
            }
            else
            {
                corpo = Encoding.ASCII.GetBytes("Não encontrado");
                tipo = "text/plain; charset=utf-8";
                codigo = "404 Not Found";
            }
            byte[] cabecalho = Encoding.ASCII.GetBytes("HTTP/1.1 " + codigo + "\r\n" +
                "Content-Type: " + tipo + "\r\nContent-Length: " + corpo.Length +
                "\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");
            fluxo.Write(cabecalho, 0, cabecalho.Length);
            fluxo.Write(corpo, 0, corpo.Length);
        }

        public void Dispose()
        {
            aberto = false;
            servidor.Stop();
        }
    }
}
