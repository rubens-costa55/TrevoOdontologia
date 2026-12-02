using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Services
{
    /// <summary>
    /// Documentos em PDF (orçamento, receita, atestado e recibo) com a logo e
    /// os dados da clínica. Cada PDF é guardado nos documentos do paciente.
    /// </summary>
    public static class Impressao
    {
        private const string Verde = "#155E48";
        private const string Cinza = "#69766E";

        static Impressao()
        {
            // Licença gratuita do QuestPDF para empresas com receita anual abaixo de US$ 1 milhão.
            QuestPDF.Settings.License = LicenseType.Community;
        }

        private static byte[]? logoPng;

        private static byte[]? LogoPng()
        {
            if (logoPng != null) return logoPng;
            if (Logo.Completa() is not { } logo) return null;
            using var ms = new MemoryStream();
            logo.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            return logoPng = ms.ToArray();
        }

        // ================= Estrutura comum =================

        private static byte[] Documento(string titulo, Action<ColumnDescriptor> conteudo)
        {
            return QuestPDF.Fluent.Document.Create(doc => doc.Page(pagina =>
            {
                pagina.Size(PageSizes.A4);
                pagina.Margin(42);
                // Lato vem embutida no QuestPDF: o PDF sai igual em qualquer computador.
                pagina.DefaultTextStyle(t => t.FontSize(10.5f).FontFamily("Lato").FontColor("#2D3732"));

                pagina.Header().Column(c =>
                {
                    c.Item().Row(linha =>
                    {
                        if (LogoPng() is { } logo)
                            linha.ConstantItem(120).Height(70).Image(logo).FitArea();
                        linha.RelativeItem().PaddingLeft(14).AlignRight().AlignMiddle().Column(info =>
                        {
                            info.Item().AlignRight().Text(Clinica.Nome).Bold().FontSize(12).FontColor(Verde);
                            foreach (string texto in new[]
                            {
                                Clinica.Endereco,
                                string.Join("  ·  ", new[] { Clinica.Telefone, Clinica.Email }.Where(x => x != "")),
                                Clinica.Cnpj != "" ? "CNPJ " + Clinica.Cnpj : ""
                            }.Where(x => x != ""))
                                info.Item().AlignRight().Text(texto).FontSize(8.5f).FontColor(Cinza);
                        });
                    });
                    c.Item().PaddingTop(8).LineHorizontal(1.5f).LineColor(Verde);
                    c.Item().PaddingTop(16).AlignCenter().Text(titulo).Bold().FontSize(15).FontColor(Verde).LetterSpacing(0.05f);
                });

                pagina.Content().PaddingTop(18).Column(conteudo);

                pagina.Footer().Column(c =>
                {
                    c.Item().LineHorizontal(0.5f).LineColor("#D5DDD8");
                    c.Item().PaddingTop(4).Row(r =>
                    {
                        r.RelativeItem().Text($"Emitido em {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(7.5f).FontColor(Cinza);
                        r.RelativeItem().AlignRight().Text(t =>
                        {
                            t.DefaultTextStyle(x => x.FontSize(7.5f).FontColor(Cinza));
                            t.Span("Página ");
                            t.CurrentPageNumber();
                            t.Span(" de ");
                            t.TotalPages();
                        });
                    });
                });
            })).GeneratePdf();
        }

        // Na linha com duas assinaturas cada coluna tem ~240pt: a largura da linha precisa caber.
        private static void Assinatura(ColumnDescriptor c, string nome, string detalhe, float largura = 260)
        {
            c.Item().PaddingTop(60).AlignCenter().Width(largura).LineHorizontal(0.8f);
            c.Item().PaddingTop(4).AlignCenter().Text(nome).Bold();
            if (detalhe != "") c.Item().AlignCenter().Text(detalhe).FontSize(9).FontColor(Cinza);
        }

        private static string LocalEData(DateTime data)
            => (Clinica.Cidade != "" ? Clinica.Cidade + ", " : "") + data.ToString("dd 'de' MMMM 'de' yyyy", Tema.Br) + ".";

        private static DataRow Paciente(int id)
            => Db.Tabela("SELECT * FROM Pacientes WHERE Id = $id;", "$id", id).Rows[0];

        private static (string nome, string cro) Profissional(int id)
        {
            if (id <= 0) return ("", "");
            var t = Db.Tabela("SELECT Nome, COALESCE(CRO, '') AS CRO FROM Profissionais WHERE Id = $id;", "$id", id);
            return t.Rows.Count == 0 ? ("", "") : ((string)t.Rows[0]["Nome"], (string)t.Rows[0]["CRO"]);
        }

        /// <summary>"Cirurgiã-dentista · CRO 123" (usa "Cirurgiã" quando o nome começa com "Dra.").</summary>
        private static string Titulo((string nome, string cro) prof)
        {
            string titulo = prof.nome.StartsWith("Dra", StringComparison.OrdinalIgnoreCase) ? "Cirurgiã-dentista" : "Cirurgião-dentista";
            return prof.cro != "" ? $"{titulo} · CRO {prof.cro}" : titulo;
        }

        private static void DadosPaciente(ColumnDescriptor c, DataRow p)
        {
            c.Item().Background("#F4F8F6").Padding(10).Column(d =>
            {
                d.Item().Text(t => { t.Span("Paciente: ").SemiBold(); t.Span((string)p["NomeCompleto"]); });
                var linha = new List<string>();
                if (p["CPF"] is string cpf && cpf != "") linha.Add("CPF " + Tema.FormatarCpf(cpf));
                int idade = Tema.Idade(p["DataNascimento"]);
                if (idade >= 0) linha.Add(idade + " anos");
                if (p["Telefone"] is string tel && tel != "") linha.Add(tel);
                if (linha.Count > 0) d.Item().Text(string.Join("   ·   ", linha)).FontSize(9).FontColor(Cinza);
            });
        }

        // ================= Documentos =================

        public static byte[] Orcamento(int orcamentoId)
        {
            DataRow o = Db.Tabela("SELECT * FROM Orcamentos WHERE Id = $id;", "$id", orcamentoId).Rows[0];
            DataRow p = Paciente(Convert.ToInt32(o["PacienteId"]));
            var itens = Db.Tabela("SELECT Procedimento, COALESCE(Dente, '') AS Dente, Valor FROM OrcamentoItens WHERE OrcamentoId = $id ORDER BY Id;", "$id", orcamentoId);
            var prof = Profissional(o["ProfissionalId"] == DBNull.Value ? 0 : Convert.ToInt32(o["ProfissionalId"]));
            decimal subtotal = Convert.ToDecimal(o["Subtotal"]), desconto = Convert.ToDecimal(o["Desconto"]);
            decimal total = Convert.ToDecimal(o["Total"]), entrada = Convert.ToDecimal(o["Entrada"]);
            int parcelas = Convert.ToInt32(o["Parcelas"]);

            return Documento($"ORÇAMENTO Nº {orcamentoId}", c =>
            {
                c.Spacing(10);
                DadosPaciente(c, p);
                c.Item().Text($"Data: {Tema.DataBr(o["Data"])}     Válido até: {Tema.DataBr(o["Validade"])}").FontSize(9.5f);

                c.Item().Table(tabela =>
                {
                    tabela.ColumnsDefinition(col => { col.ConstantColumn(28); col.RelativeColumn(); col.ConstantColumn(70); col.ConstantColumn(95); });
                    tabela.Header(h =>
                    {
                        foreach (var (texto, direita) in new[] { ("#", false), ("Procedimento", false), ("Dente", false), ("Valor", true) })
                        {
                            var cel = h.Cell().Background(Verde).Padding(6);
                            (direita ? cel.AlignRight() : cel).Text(texto).FontColor(Colors.White).SemiBold().FontSize(9.5f);
                        }
                    });
                    int n = 1;
                    foreach (DataRow i in itens.Rows)
                    {
                        string fundo = n % 2 == 0 ? "#F4F8F6" : "#FFFFFF";
                        tabela.Cell().Background(fundo).Padding(6).Text((n++).ToString()).FontColor(Cinza);
                        tabela.Cell().Background(fundo).Padding(6).Text((string)i["Procedimento"]);
                        tabela.Cell().Background(fundo).Padding(6).Text((string)i["Dente"]);
                        tabela.Cell().Background(fundo).Padding(6).AlignRight().Text(Tema.Moeda(i["Valor"]));
                    }
                });

                c.Item().AlignRight().Width(240).Column(t =>
                {
                    LinhaValor(t, "Subtotal", Tema.Moeda(subtotal), false);
                    if (desconto > 0) LinhaValor(t, "Desconto", "- " + Tema.Moeda(desconto), false);
                    LinhaValor(t, "Total", Tema.Moeda(total), true);
                });

                c.Item().PaddingTop(6).Text("Condições de pagamento").Bold().FontColor(Verde);
                c.Item().Text(DescreverPagamento(total, entrada, parcelas, Convert.ToString(o["FormaPagamento"]) ?? "",
                    Tema.DataIso(o["PrimeiroVencimento"]) ?? DateTime.Today));
                if (o["Observacoes"] is string obs && obs.Trim() != "")
                {
                    c.Item().PaddingTop(6).Text("Observações").Bold().FontColor(Verde);
                    c.Item().Text(obs);
                }

                c.Item().PaddingTop(10).Text(LocalEData(Tema.DataIso(o["Data"]) ?? DateTime.Today));
                c.Item().Row(r =>
                {
                    r.RelativeItem().Column(a => Assinatura(a, (string)p["NomeCompleto"], "Paciente / responsável", 200));
                    r.ConstantItem(30);
                    r.RelativeItem().Column(a => Assinatura(a, prof.nome != "" ? prof.nome : Clinica.Nome, prof.cro != "" ? "CRO " + prof.cro : "", 200));
                });
            });
        }

        private static void LinhaValor(ColumnDescriptor c, string rotulo, string valor, bool destaque)
        {
            c.Item().BorderBottom(destaque ? 0 : 0.5f).BorderColor("#D5DDD8").PaddingVertical(4).Row(r =>
            {
                var esq = r.RelativeItem().Text(rotulo);
                var dir = r.RelativeItem().AlignRight().Text(valor);
                if (destaque)
                {
                    esq.Bold().FontSize(12).FontColor(Verde);
                    dir.Bold().FontSize(12).FontColor(Verde);
                }
            });
        }

        /// <summary>Texto como "Entrada de R$ 500,00 + 5x de R$ 300,00 no cartão".</summary>
        public static string DescreverPagamento(decimal total, decimal entrada, int parcelas, string forma, DateTime primeiroVencimento)
        {
            string meio = forma != "" ? $" ({forma})" : "";
            if (parcelas <= 1 && entrada <= 0) return $"À vista: {Tema.Moeda(total)}{meio}, vencimento em {primeiroVencimento:dd/MM/yyyy}.";
            decimal restante = total - entrada;
            string texto = entrada > 0 ? $"Entrada de {Tema.Moeda(entrada)} + " : "";
            texto += parcelas <= 1
                ? $"1 parcela de {Tema.Moeda(restante)}"
                : $"{parcelas}x de {Tema.Moeda(Math.Round(restante / parcelas, 2))}";
            return texto + $"{meio}, primeira parcela em {primeiroVencimento:dd/MM/yyyy}.";
        }

        public static byte[] Receita(int pacienteId, int profissionalId, DateTime data, string prescricao)
        {
            DataRow p = Paciente(pacienteId);
            var prof = Profissional(profissionalId);
            return Documento("RECEITUÁRIO", c =>
            {
                c.Spacing(12);
                DadosPaciente(c, p);
                c.Item().PaddingTop(10).MinHeight(320).Text(prescricao).FontSize(11.5f).LineHeight(1.5f);
                c.Item().Text(LocalEData(data));
                Assinatura(c, prof.nome, Titulo(prof));
            });
        }

        public static byte[] Atestado(int pacienteId, int profissionalId, DateTime data, string horaInicio, string horaFim,
            int diasAfastamento, string cid)
        {
            DataRow p = Paciente(pacienteId);
            var prof = Profissional(profissionalId);
            string nome = (string)p["NomeCompleto"];
            string cpf = p["CPF"] is string c1 && c1 != "" ? $", CPF {Tema.FormatarCpf(c1)}," : "";

            string texto = $"Atesto, para os devidos fins, que {nome}{cpf} esteve sob atendimento odontológico nesta clínica " +
                           $"no dia {data:dd/MM/yyyy}, das {horaInicio} às {horaFim}";
            texto += diasAfastamento > 0
                ? $", necessitando de {diasAfastamento} ({Extenso.Numero(diasAfastamento)}) dia(s) de afastamento de suas atividades a partir desta data."
                : ".";

            return Documento(diasAfastamento > 0 ? "ATESTADO ODONTOLÓGICO" : "ATESTADO DE COMPARECIMENTO", c =>
            {
                c.Spacing(14);
                c.Item().PaddingTop(30).Text(texto).FontSize(12).LineHeight(1.7f).Justify();
                if (cid.Trim() != "") c.Item().Text($"CID: {cid.Trim()}").FontSize(11);
                c.Item().PaddingTop(30).Text(LocalEData(data));
                Assinatura(c, prof.nome, Titulo(prof));
            });
        }

        public static byte[] Recibo(int lancamentoId)
        {
            DataRow l = Db.Tabela("SELECT * FROM Lancamentos WHERE Id = $id;", "$id", lancamentoId).Rows[0];
            DataRow? p = l["PacienteId"] == DBNull.Value ? null : Paciente(Convert.ToInt32(l["PacienteId"]));
            decimal valor = Convert.ToDecimal(l["Valor"]);
            DateTime pago = Tema.DataIso(l["DataPagamento"]) ?? DateTime.Today;
            string pagador = p == null ? "—" : (string)p["NomeCompleto"] +
                             (p["CPF"] is string cpf && cpf != "" ? $", CPF {Tema.FormatarCpf(cpf)}," : "");
            string forma = Convert.ToString(l["FormaPagamento"]) is { Length: > 0 } f ? $", pago via {f}" : "";

            return Documento($"RECIBO Nº {lancamentoId}", c =>
            {
                c.Spacing(14);
                c.Item().AlignRight().Background("#F4F8F6").Padding(10).Text(Tema.Moeda(valor)).Bold().FontSize(16).FontColor(Verde);
                c.Item().PaddingTop(10).Text(
                    $"Recebemos de {pagador} a importância de {Tema.Moeda(valor)} ({Extenso.Reais(valor)}), " +
                    $"referente a {l["Descricao"]}{forma}, em {pago:dd/MM/yyyy}.").FontSize(12).LineHeight(1.7f).Justify();
                c.Item().Text("Para clareza, firmamos o presente recibo.").FontSize(12);
                c.Item().PaddingTop(20).Text(LocalEData(pago));
                Assinatura(c, Clinica.Nome, Clinica.Cnpj != "" ? "CNPJ " + Clinica.Cnpj : "");
            });
        }

        // ================= Guardar e abrir =================

        /// <summary>Guarda o PDF nos documentos do paciente e abre para imprimir.</summary>
        public static void GuardarEAbrir(int? pacienteId, string nome, string categoria, byte[] pdf)
        {
            string caminho;
            if (pacienteId is > 0)
            {
                string relativo = Path.Combine(pacienteId.Value.ToString(), $"{Guid.NewGuid():N}.pdf");
                caminho = Path.Combine(Database.PastaDocumentos, relativo);
                Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
                File.WriteAllBytes(caminho, pdf);
                Db.Executar(@"INSERT INTO Documentos (PacienteId, Nome, Categoria, Arquivo, DataDocumento)
                              VALUES ($p, $n, $c, $a, $d);",
                    "$p", pacienteId.Value, "$n", nome, "$c", categoria, "$a", relativo, "$d", Db.Data(DateTime.Today));
            }
            else
            {
                caminho = Path.Combine(Path.GetTempPath(), $"Trevo - {nome} {DateTime.Now:yyyyMMdd-HHmmss}.pdf");
                File.WriteAllBytes(caminho, pdf);
            }
            Externo.Abrir(caminho, "o PDF (ele já foi salvo" + (pacienteId.HasValue ? " nos Documentos do paciente)" : ")"));
        }
    }
}
