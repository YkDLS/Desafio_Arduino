using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Arduino
{
    public sealed class ArduinoIHM : Form
    {
        private readonly ArduinoBLL controle = new ArduinoBLL();
        private readonly SQLiteLog historico;
        private WokwiTcp wokwi;
        private readonly Timer esperaArduino = new Timer();
        private readonly Button[] botoes = new Button[8];
        private readonly Label[] indicadores = new Label[8];
        private readonly Button conectar = new Button();
        private readonly Button desligarTodos = new Button();
        private readonly Label status = new Label();
        private readonly Label bits = new Label();
        private readonly DataGridView tabela = new DataGridView();

        public ArduinoIHM()
        {
            Text = "Automação de 8 LEDs";
            Size = new Size(940, 720);
            MinimumSize = new Size(780, 650);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);
            BackColor = Color.FromArgb(247, 249, 252);
            historico = new SQLiteLog(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "automacao.db"));
            esperaArduino.Interval = 1800;
            esperaArduino.Tick += InicializarSaidas;
            MontarTela();
            AtualizarEstado();
            AtualizarHistorico();
        }

        private void MontarTela()
        {
            var portaLabel = new Label { Text = "Conexão: Wokwi (VS Code)", Location = new Point(26, 41), AutoSize = true };
            conectar.Text = "Conectar";
            conectar.Location = new Point(300, 34);
            conectar.Size = new Size(130, 33);
            conectar.Click += ConectarOuDesconectar;
            status.Text = "Desconectado";
            status.ForeColor = Color.Firebrick;
            status.Location = new Point(450, 40);
            status.Size = new Size(240, 25);
            bits.Font = new Font("Consolas", 13F, FontStyle.Bold);
            bits.Location = new Point(25, 83);
            bits.Size = new Size(480, 28);

            var grade = new TableLayoutPanel { Location = new Point(24, 121), Size = new Size(876, 220),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ColumnCount = 4, RowCount = 2, CellBorderStyle = TableLayoutPanelCellBorderStyle.None };
            for (int coluna = 0; coluna < 4; coluna++) grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            for (int linha = 0; linha < 2; linha++) grade.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            for (int i = 0; i < 8; i++)
            {
                int dispositivo = i + 1;
                var painel = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4),
                    BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                var nome = new Label { Text = "LED " + dispositivo, Location = new Point(12, 10),
                    Size = new Size(100, 26), Font = new Font("Segoe UI", 11F, FontStyle.Bold) };
                indicadores[i] = new Label { Text = "Desligado", Location = new Point(113, 13),
                    Size = new Size(90, 24), ForeColor = Color.DimGray };
                botoes[i] = new Button { Tag = dispositivo, Text = "Ligar", Location = new Point(12, 48),
                    Size = new Size(180, 43), Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
                botoes[i].Click += AlternarDispositivo;
                painel.Controls.Add(nome);
                painel.Controls.Add(indicadores[i]);
                painel.Controls.Add(botoes[i]);
                grade.Controls.Add(painel, i % 4, i / 4);
            }
            desligarTodos.Text = "Desligar todos os LEDs";
            desligarTodos.Location = new Point(24, 353);
            desligarTodos.Size = new Size(230, 39);
            desligarTodos.Click += DesligarTodos;
            var historicoLabel = new Label { Text = "Histórico de ações (100 mais recentes)",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold), Location = new Point(24, 407), Size = new Size(600, 28) };
            tabela.Location = new Point(24, 440);
            tabela.Size = new Size(876, 220);
            tabela.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tabela.ReadOnly = true;
            tabela.AllowUserToAddRows = false;
            tabela.AllowUserToDeleteRows = false;
            tabela.RowHeadersVisible = false;
            tabela.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            tabela.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            tabela.Columns.Add("dataHora", "Data e hora");
            tabela.Columns.Add("dispositivo", "Dispositivo");
            tabela.Columns.Add("acao", "Ação");
            Controls.AddRange(new Control[] { portaLabel, conectar,
                status, bits, grade, desligarTodos, historicoLabel, tabela });
        }

        private void ConectarOuDesconectar(object sender, EventArgs e)
        {
            if (EstaConectado)
            {
                Desconectar();
                return;
            }
            try
            {
                wokwi = new WokwiTcp();
                wokwi.Open("127.0.0.1", 4000);
                conectar.Enabled = false;
                status.Text = "Conectando e sincronizando LEDs...";
                status.ForeColor = Color.DarkOrange;
                esperaArduino.Start();
            }
            catch (Exception erro)
            {
                Desconectar();
                MessageBox.Show("Não foi possível conectar: " + erro.Message, "Erro de conexão");
            }
        }

        private void InicializarSaidas(object sender, EventArgs e)
        {
            esperaArduino.Stop();
            try
            {
                // Sincronizamos o estado do Arduino simulado e da tela.
                for (int dispositivo = 1; dispositivo <= 8; dispositivo++) EnviarERegistrar(dispositivo, false);
                conectar.Enabled = true;
                conectar.Text = "Desconectar";
                status.Text = "Conectado ao Wokwi";
                status.ForeColor = Color.DarkGreen;
                AtualizarEstado();
            }
            catch (Exception erro)
            {
                FalhaNaOperacao(erro);
            }
        }

        private void AlternarDispositivo(object sender, EventArgs e)
        {
            int dispositivo = (int)((Button)sender).Tag;
            try
            {
                EnviarERegistrar(dispositivo, !controle.EstaLigado(dispositivo));
            }
            catch (Exception erro)
            {
                FalhaNaOperacao(erro);
            }
        }

        private void DesligarTodos(object sender, EventArgs e)
        {
            try
            {
                for (int dispositivo = 1; dispositivo <= 8; dispositivo++)
                    if (controle.EstaLigado(dispositivo)) EnviarERegistrar(dispositivo, false);
            }
            catch (Exception erro)
            {
                FalhaNaOperacao(erro);
            }
        }

        private void EnviarERegistrar(int dispositivo, bool ligar)
        {
            if (!EstaConectado) throw new InvalidOperationException("Wokwi desconectado.");
            string comando = dispositivo + ":" + (ligar ? "1" : "0");
            wokwi.WriteLine(comando);
            controle.Definir(dispositivo, ligar);
            AtualizarEstado();
            historico.Registrar(dispositivo, ligar);
            AtualizarHistorico();
        }

        private void AtualizarEstado()
        {
            bits.Text = "Pinos 8 → 1: " + controle.MostrarBits();
            bool habilitado = EstaConectado && !esperaArduino.Enabled && conectar.Enabled;
            for (int i = 0; i < 8; i++)
            {
                bool ligado = controle.EstaLigado(i + 1);
                botoes[i].Text = ligado ? "Desligar" : "Ligar";
                botoes[i].Enabled = habilitado;
                indicadores[i].Text = ligado ? "Ligado" : "Desligado";
                indicadores[i].ForeColor = ligado ? Color.DarkGreen : Color.DimGray;
            }
            desligarTodos.Enabled = habilitado && controle.Estado != 0;
        }

        private void AtualizarHistorico()
        {
            tabela.Rows.Clear();
            foreach (Registro registro in historico.ListarRecentes())
                tabela.Rows.Add(registro.DataHora, "LED " + registro.Dispositivo, registro.Acao);
        }

        private void FalhaNaOperacao(Exception erro)
        {
            Desconectar();
            MessageBox.Show("A operação foi interrompida. Confira o estado dos LEDs e reconecte.\n\n" +
                erro.Message, "Falha de comunicação ou registro");
        }

        private void Desconectar()
        {
            esperaArduino.Stop();
            if (wokwi != null) { wokwi.Dispose(); wokwi = null; }
            conectar.Enabled = true;
            conectar.Text = "Conectar";
            status.Text = "Desconectado";
            status.ForeColor = Color.Firebrick;
            AtualizarEstado();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            esperaArduino.Stop();
            if (wokwi != null) wokwi.Dispose();
            historico.Dispose();
            base.OnFormClosed(e);
        }

        private bool EstaConectado
        {
            get { return wokwi != null && wokwi.IsOpen; }
        }
    }
}
