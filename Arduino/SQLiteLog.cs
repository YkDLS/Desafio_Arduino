using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Arduino
{
    internal sealed class Registro
    {
        public string DataHora;
        public int Dispositivo;
        public string Acao;
    }

    // winsqlite3.dll é a biblioteca SQLite nativa distribuída com o Windows 10/11.
    // O acesso direto evita instalar pacotes NuGet ou um servidor de banco de dados.
    internal sealed class SQLiteLog : IDisposable
    {
        private const int SQLITE_OK = 0;
        private const int SQLITE_DONE = 101;
        private const int SQLITE_OPEN_READWRITE = 2;
        private const int SQLITE_OPEN_CREATE = 4;
        private IntPtr banco;

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_open_v2(byte[] arquivo, out IntPtr db, int flags, IntPtr vfs);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_close(IntPtr db);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_busy_timeout(IntPtr db, int milissegundos);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_exec(IntPtr db, byte[] sql, IntPtr callback, IntPtr contexto, out IntPtr erro);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void sqlite3_free(IntPtr ponteiro);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_errmsg(IntPtr db);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int comprimento, out IntPtr comando, IntPtr resto);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_text(IntPtr comando, int indice, byte[] valor, int comprimento, IntPtr destrutor);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_int(IntPtr comando, int indice, int valor);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_step(IntPtr comando);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_column_text(IntPtr comando, int indice);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_column_int(IntPtr comando, int indice);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_finalize(IntPtr comando);

        public SQLiteLog(string caminho)
        {
            if (string.IsNullOrEmpty(caminho)) throw new ArgumentException("Caminho do banco inválido.", "caminho");
            string pasta = Path.GetDirectoryName(Path.GetFullPath(caminho));
            if (!Directory.Exists(pasta)) Directory.CreateDirectory(pasta);
            int resultado = sqlite3_open_v2(Utf8(caminho), out banco, SQLITE_OPEN_READWRITE | SQLITE_OPEN_CREATE, IntPtr.Zero);
            if (resultado != SQLITE_OK)
            {
                string mensagem = banco == IntPtr.Zero ? "Não foi possível abrir o banco SQLite." : MensagemErro();
                Dispose();
                throw new InvalidOperationException(mensagem);
            }
            try
            {
                Verificar(sqlite3_busy_timeout(banco, 5000));
                Executar("CREATE TABLE IF NOT EXISTS acoes (" +
                    "id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                    "data_hora TEXT NOT NULL, " +
                    "dispositivo INTEGER NOT NULL CHECK (dispositivo BETWEEN 1 AND 8), " +
                    "acao TEXT NOT NULL CHECK (acao IN ('Ligar', 'Desligar')))");
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Registrar(int dispositivo, bool ligar)
        {
            if (dispositivo < 1 || dispositivo > 8) throw new ArgumentOutOfRangeException("dispositivo");
            IntPtr comando;
            Verificar(sqlite3_prepare_v2(banco,
                Utf8("INSERT INTO acoes (data_hora, dispositivo, acao) VALUES (?, ?, ?)"), -1,
                out comando, IntPtr.Zero));
            try
            {
                VincularTexto(comando, 1, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                Verificar(sqlite3_bind_int(comando, 2, dispositivo));
                VincularTexto(comando, 3, ligar ? "Ligar" : "Desligar");
                if (sqlite3_step(comando) != SQLITE_DONE) throw new InvalidOperationException(MensagemErro());
            }
            finally
            {
                sqlite3_finalize(comando);
            }
        }

        public List<Registro> ListarRecentes()
        {
            var registros = new List<Registro>();
            IntPtr comando;
            Verificar(sqlite3_prepare_v2(banco,
                Utf8("SELECT data_hora, dispositivo, acao FROM acoes ORDER BY id DESC LIMIT 100"), -1,
                out comando, IntPtr.Zero));
            try
            {
                int resultado;
                while ((resultado = sqlite3_step(comando)) == 100)
                {
                    registros.Add(new Registro
                    {
                        DataHora = LerUtf8(sqlite3_column_text(comando, 0)),
                        Dispositivo = sqlite3_column_int(comando, 1),
                        Acao = LerUtf8(sqlite3_column_text(comando, 2))
                    });
                }
                if (resultado != SQLITE_DONE) throw new InvalidOperationException(MensagemErro());
            }
            finally
            {
                sqlite3_finalize(comando);
            }
            return registros;
        }

        private void VincularTexto(IntPtr comando, int indice, string valor)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(valor);
            // SQLITE_TRANSIENT copia o valor antes do retorno desta chamada.
            Verificar(sqlite3_bind_text(comando, indice, bytes, bytes.Length, new IntPtr(-1)));
        }

        private void Executar(string sql)
        {
            IntPtr erro;
            int resultado = sqlite3_exec(banco, Utf8(sql), IntPtr.Zero, IntPtr.Zero, out erro);
            if (resultado != SQLITE_OK)
            {
                string mensagem = erro == IntPtr.Zero ? MensagemErro() : LerUtf8(erro);
                if (erro != IntPtr.Zero) sqlite3_free(erro);
                throw new InvalidOperationException(mensagem);
            }
        }

        private void Verificar(int resultado)
        {
            if (resultado != SQLITE_OK) throw new InvalidOperationException(MensagemErro());
        }

        private string MensagemErro()
        {
            return banco == IntPtr.Zero ? "Banco SQLite indisponível." : LerUtf8(sqlite3_errmsg(banco));
        }

        private static string LerUtf8(IntPtr ponteiro)
        {
            if (ponteiro == IntPtr.Zero) return string.Empty;
            int tamanho = 0;
            while (Marshal.ReadByte(ponteiro, tamanho) != 0) tamanho++;
            byte[] bytes = new byte[tamanho];
            Marshal.Copy(ponteiro, bytes, 0, tamanho);
            return Encoding.UTF8.GetString(bytes);
        }

        private static byte[] Utf8(string texto)
        {
            return Encoding.UTF8.GetBytes(texto + "\0");
        }

        public void Dispose()
        {
            if (banco != IntPtr.Zero)
            {
                sqlite3_close(banco);
                banco = IntPtr.Zero;
            }
        }
    }
}
