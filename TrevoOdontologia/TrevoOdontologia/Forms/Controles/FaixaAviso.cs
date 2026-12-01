using System;
using System.Drawing;
using System.Windows.Forms;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms.Controles
{
    /// <summary>Faixa de aviso no topo da tela (sucesso, alerta ou informação), com botões opcionais.</summary>
    public class FaixaAviso : Panel
    {
        public enum Tipo { Sucesso, Alerta, Info }

        private readonly Label texto;
        private readonly FlowLayoutPanel botoes;

        public FaixaAviso()
        {
            Dock = DockStyle.Top;
            Height = 46;
            Visible = false;
            Padding = new Padding(14, 0, 8, 0);
            Margin = new Padding(0, 0, 0, 10);

            texto = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Tema.Fonte(9.5F),
                AutoEllipsis = true
            };
            botoes = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Color.Transparent
            };
            Controls.Add(texto);
            Controls.Add(botoes);
        }

        public void Mostrar(Tipo tipo, string mensagem, params (string texto, Action acao)[] acoes)
        {
            (Color frente, Color fundo) = tipo switch
            {
                Tipo.Sucesso => (Tema.Verde, Tema.VerdeClaro),
                Tipo.Alerta => (Tema.Vermelho, Tema.VermelhoClaro),
                _ => (Tema.TextoSuave, Tema.CinzaClaro)
            };
            BackColor = fundo;
            texto.ForeColor = frente;
            texto.Text = mensagem;

            botoes.Controls.Clear();
            var fechar = new Button
            {
                Text = "✕",
                Width = 32,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                ForeColor = frente,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                Margin = new Padding(4, 0, 0, 0),
                TabStop = false
            };
            fechar.FlatAppearance.BorderSize = 0;
            fechar.Click += (_, _) => Visible = false;
            botoes.Controls.Add(fechar);

            for (int i = acoes.Length - 1; i >= 0; i--)
            {
                var (rotulo, acao) = acoes[i];
                var b = Tema.Botao(rotulo, false);
                b.Height = 32;
                b.Margin = new Padding(6, 0, 0, 0);
                b.ForeColor = frente;
                b.FlatAppearance.BorderColor = frente;
                b.BackColor = Color.White;
                b.Click += (_, _) => acao();
                botoes.Controls.Add(b);
            }
            Visible = true;
        }
    }
}
