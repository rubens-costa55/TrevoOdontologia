using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms
{
    /// <summary>Janelas de lançamento e pagamento usadas pelo Financeiro e pela ficha do paciente.</summary>
    public static class Financas
    {
        public static readonly string[] Formas =
            { "PIX", "Dinheiro", "Cartão de crédito", "Cartão de débito", "Boleto", "Transferência", "Convênio" };

        public static readonly string[] CategoriasReceita = { "Tratamento", "Consulta", "Convênio", "Outros" };

        public static readonly string[] CategoriasDespesa =
            { "Aluguel", "Materiais", "Laboratório", "Salários", "Impostos", "Equipamentos", "Marketing", "Contas de consumo", "Outros" };

        /// <summary>Status para exibir: Pago, Em atraso ou A receber / A pagar.</summary>
        public static string StatusExibicao(string tipo, object? status, object? vencimento)
        {
            if (Convert.ToString(status) == "Pago") return "Pago";
            DateTime? venc = Tema.DataIso(vencimento);
            if (venc.HasValue && venc.Value.Date < DateTime.Today) return "Em atraso";
            return tipo == "Despesa" ? "A pagar" : "A receber";
        }

        public static bool EditarLancamento(IWin32Window dono, int id, string tipo = "Receita", int pacienteId = 0)
        {
            DataRow? atual = id == 0 ? null : Db.Tabela("SELECT * FROM Lancamentos WHERE Id = $id;", "$id", id).Rows[0];
            if (atual != null) tipo = (string)atual["Tipo"];
            bool receita = tipo == "Receita";

            object pacAtual = atual?["PacienteId"] ?? (pacienteId > 0 ? pacienteId : DBNull.Value);
            var pacientes = Db.Tabela("SELECT Id, NomeCompleto FROM Pacientes WHERE Ativo = 1 OR Id = $p ORDER BY NomeCompleto;", "$p", pacAtual);

            using var d = new DialogoCadastro((id == 0 ? "Nova " : "Editar ") + (receita ? "receita" : "despesa"));
            var descricao = d.Texto("Descrição *", atual?["Descricao"] as string, 150);
            ComboBox? paciente = receita
                ? d.ListaTabela("Paciente", pacientes, "NomeCompleto", "Id", pacAtual, permitirVazio: true)
                : null;
            var categoria = d.Lista("Categoria", receita ? CategoriasReceita : CategoriasDespesa,
                atual?["Categoria"] as string ?? (receita ? "Tratamento" : "Materiais"), editavel: true);
            var txtValor = d.Texto("Valor (R$) *", atual == null ? "" : Convert.ToDecimal(atual["Valor"]).ToString("N2", Tema.Br), 15);
            var vencimento = d.Data("Vencimento *", Tema.DataIso(atual?["Vencimento"]) ?? DateTime.Today);
            var pago = d.Opcao("Situação", receita ? "Já recebido" : "Já pago", atual?["Status"] as string == "Pago");
            var forma = d.Lista("Forma de pagamento", new[] { "" }.Concat(Formas), atual?["FormaPagamento"] as string ?? "");
            var dataPag = d.Data("Data do pagamento", Tema.DataIso(atual?["DataPagamento"]) ?? DateTime.Today);

            void AtualizarCampos() => forma.Enabled = dataPag.Enabled = pago.Checked;
            pago.CheckedChanged += (_, _) => AtualizarCampos();
            AtualizarCampos();

            decimal valor = 0;
            d.Validar = () =>
            {
                if (descricao.Text.Trim().Length < 2) return "Informe a descrição.";
                if (!Tema.LerMoeda(txtValor.Text, out valor) || valor <= 0) return "Informe um valor maior que zero.";
                if (pago.Checked && forma.Text == "") return "Informe a forma de pagamento.";
                return null;
            };
            if (d.ShowDialog(dono) != DialogResult.OK) return false;

            object[] p =
            {
                "$tipo", tipo, "$desc", descricao.Text.Trim(),
                "$pac", paciente == null ? DBNull.Value : Db.Nulo(DialogoCadastro.IdSelecionado(paciente)),
                "$cat", Db.Nulo(categoria.Text), "$v", valor, "$venc", Db.Data(vencimento.Value),
                "$st", pago.Checked ? "Pago" : "Pendente",
                "$forma", pago.Checked ? (object)forma.Text : DBNull.Value,
                "$dp", pago.Checked ? (object)Db.Data(dataPag.Value) : DBNull.Value, "$id", id
            };
            try
            {
                if (id == 0)
                    Db.Executar(@"INSERT INTO Lancamentos (Tipo, Descricao, PacienteId, Categoria, Valor, Vencimento, Status, FormaPagamento, DataPagamento)
                                  VALUES ($tipo, $desc, $pac, $cat, $v, $venc, $st, $forma, $dp);", p);
                else
                    Db.Executar(@"UPDATE Lancamentos SET Descricao = $desc, PacienteId = $pac, Categoria = $cat, Valor = $v,
                                  Vencimento = $venc, Status = $st, FormaPagamento = $forma, DataPagamento = $dp WHERE Id = $id;", p);
                return true;
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível salvar o lançamento.", ex);
                return false;
            }
        }

        public static bool RegistrarPagamento(IWin32Window dono, int id)
        {
            DataRow l = Db.Tabela("SELECT * FROM Lancamentos WHERE Id = $id;", "$id", id).Rows[0];
            if (l["Status"] as string == "Pago")
            {
                Tema.Info("Este lançamento já está pago.");
                return false;
            }
            bool receita = l["Tipo"] as string == "Receita";

            using var d = new DialogoCadastro(receita ? "Registrar recebimento" : "Registrar pagamento");
            d.Texto("Lançamento", l["Descricao"] as string).ReadOnly = true;
            d.Texto("Valor", Tema.Moeda(l["Valor"])).ReadOnly = true;
            var forma = d.Lista("Forma de pagamento *", Formas, "PIX");
            var data = d.Data("Data *", DateTime.Today);
            d.TextoBotaoSalvar = receita ? "Confirmar recebimento" : "Confirmar pagamento";
            if (d.ShowDialog(dono) != DialogResult.OK) return false;

            Db.Executar("UPDATE Lancamentos SET Status = 'Pago', FormaPagamento = $f, DataPagamento = $d WHERE Id = $id;",
                "$f", forma.Text, "$d", Db.Data(data.Value), "$id", id);
            return true;
        }

        /// <summary>Volta um lançamento pago para pendente (estorno de baixa).</summary>
        public static bool Estornar(int id)
        {
            if (!Tema.Confirmar("Desfazer a baixa deste lançamento? Ele volta a ficar pendente.")) return false;
            Db.Executar("UPDATE Lancamentos SET Status = 'Pendente', FormaPagamento = NULL, DataPagamento = NULL WHERE Id = $id;", "$id", id);
            return true;
        }

        public static bool Excluir(int id)
        {
            if (!Tema.Confirmar("Excluir este lançamento? Esta ação não pode ser desfeita.")) return false;
            Db.Executar("DELETE FROM Lancamentos WHERE Id = $id;", "$id", id);
            return true;
        }
    }
}
