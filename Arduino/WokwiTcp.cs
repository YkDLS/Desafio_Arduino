using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Arduino
{
    // O Wokwi para VS Code expõe a serial do Arduino por Telnet/RFC2217.
    internal sealed class WokwiTcp : IDisposable
    {
        private const byte IAC = 255;
        private const byte DO = 253;
        private const byte DONT = 254;
        private const byte WILL = 251;
        private const byte WONT = 252;
        private const byte SB = 250;
        private const byte SE = 240;
        private readonly object escrita = new object();
        private TcpClient cliente;
        private NetworkStream fluxo;
        private Thread leitor;
        private volatile bool aberto;
        public event Action<string> LinhaRecebida;

        public bool IsOpen { get { return aberto; } }

        public void Open(string host, int port)
        {
            if (aberto) throw new InvalidOperationException("Já conectado ao Wokwi.");
            cliente = new TcpClient();
            try
            {
                cliente.NoDelay = true;
                cliente.Connect(host, port);
                fluxo = cliente.GetStream();
                fluxo.WriteTimeout = 1500;
                aberto = true;
                leitor = new Thread(LerTelnet) { IsBackground = true, Name = "Wokwi RFC2217" };
                leitor.Start();
                // Solicita comunicação binária, sem eco local, e o canal serial RFC2217.
                EnviarControle(new byte[] { IAC, WILL, 0, IAC, DO, 0,
                    IAC, WILL, 3, IAC, DO, 3, IAC, WILL, 44, IAC, DO, 44 });
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void WriteLine(string linha)
        {
            if (!aberto) throw new IOException("O Wokwi não está conectado.");
            byte[] dados = Encoding.ASCII.GetBytes(linha + "\n");
            lock (escrita)
            {
                fluxo.Write(dados, 0, dados.Length);
            }
        }

        private void EnviarControle(byte[] bytes)
        {
            lock (escrita)
            {
                if (aberto) fluxo.Write(bytes, 0, bytes.Length);
            }
        }

        private void LerTelnet()
        {
            NetworkStream entrada = fluxo;
            var linha = new StringBuilder();
            int estado = 0; // 0: dados, 1: após IAC, 2: opção, 3: subnegociação, 4: IAC em subnegociação
            int comando = 0;
            try
            {
                while (aberto)
                {
                    int valor = entrada.ReadByte();
                    if (valor < 0) break;
                    if (estado == 0)
                    {
                        if (valor == IAC) estado = 1;
                        else if (valor == '\n')
                        {
                            Action<string> handler = LinhaRecebida;
                            if (handler != null)
                            {
                                try { handler(linha.ToString()); }
                                catch { /* A leitura serial continua mesmo se um observador falhar. */ }
                            }
                            linha.Length = 0;
                        }
                        else if (valor != '\r' && linha.Length < 120) linha.Append((char)valor);
                    }
                    else if (estado == 1)
                    {
                        if (valor == DO || valor == DONT || valor == WILL || valor == WONT)
                        { comando = valor; estado = 2; }
                        else if (valor == SB) estado = 3;
                        else estado = 0;
                    }
                    else if (estado == 2)
                    {
                        byte opcao = (byte)valor;
                        bool suportada = opcao == 0 || opcao == 3 || opcao == 44;
                        if (comando == DO)
                        {
                            EnviarControle(new byte[] { IAC, suportada ? WILL : WONT, opcao });
                            if (opcao == 44) ConfigurarSerial();
                        }
                        else if (comando == WILL) EnviarControle(new byte[] { IAC, suportada ? DO : DONT, opcao });
                        estado = 0;
                    }
                    else if (estado == 3) { if (valor == IAC) estado = 4; }
                    else if (estado == 4) estado = valor == SE ? 0 : 3;
                }
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            finally { aberto = false; }
        }

        private void ConfigurarSerial()
        {
            // RFC 2217: 9600 baud (0x00002580), 8 bits, sem paridade, 1 stop bit.
            EnviarControle(new byte[] { IAC, SB, 44, 1, 0, 0, 0x25, 0x80, IAC, SE });
            EnviarControle(new byte[] { IAC, SB, 44, 2, 8, IAC, SE });
            EnviarControle(new byte[] { IAC, SB, 44, 3, 1, IAC, SE });
            EnviarControle(new byte[] { IAC, SB, 44, 4, 1, IAC, SE });
        }

        public void Dispose()
        {
            aberto = false;
            if (fluxo != null) { fluxo.Close(); fluxo = null; }
            if (cliente != null) { cliente.Close(); cliente = null; }
        }
    }
}
