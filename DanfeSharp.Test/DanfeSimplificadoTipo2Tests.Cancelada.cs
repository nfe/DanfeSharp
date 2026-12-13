using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using DanfeSharp.Esquemas.NFe;
using DanfeSharp.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using org.pdfclown.tools;
using PdfFile = org.pdfclown.files.File;

namespace DanfeSharp.Test
{
    /// <summary>
    /// Marca "DOCUMENTO CANCELADO" no DANFE Simplificado Tipo 2 (nfe/DanfeSharp#68).
    /// See openspec/specs/danfe-simplificado-tipo-2/spec.md
    /// </summary>
    public partial class DanfeSimplificadoTipo2Tests
    {
        private const string MarcaCancelada = "DOCUMENTO CANCELADO";

        private static List<string> TextoPorPagina(string pdfPath)
        {
            var paginas = new List<string>();
            using (var file = new PdfFile(pdfPath))
            {
                var extractor = new TextExtractor();
                foreach (var page in file.Document.Pages)
                {
                    var sb = new StringBuilder();
                    foreach (var pair in extractor.Extract(page))
                        foreach (var textString in pair.Value)
                            sb.AppendLine(textString.Text);
                    paginas.Add(sb.ToString());
                }
            }
            return paginas;
        }

        [TestMethod]
        public void Cancelada_IsCancelled_DesenhaMarcaNaPagina()
        {
            var model = CriarViewModelTipo2();
            model.IsCancelled = true;
            model.CodigoStatusReposta = 100;

            var path = GerarPdfETexto(model, "Cancelada_IsCancelled.pdf");

            StringAssert.Contains(LeitorPdfTeste.ExtrairTexto(path), MarcaCancelada);
        }

        [TestMethod]
        public void Cancelada_CStat101_DesenhaMarca()
        {
            var model = CriarViewModelTipo2();
            model.IsCancelled = false;
            model.CodigoStatusReposta = 101;

            var path = GerarPdfETexto(model, "Cancelada_CStat101.pdf");

            StringAssert.Contains(LeitorPdfTeste.ExtrairTexto(path), MarcaCancelada);
        }

        [TestMethod]
        public void NaoCancelada_CStat100_NaoDesenhaMarca()
        {
            var model = CriarViewModelTipo2();
            model.IsCancelled = false;
            model.CodigoStatusReposta = 100;

            var path = GerarPdfETexto(model, "NaoCancelada_CStat100.pdf");

            Assert.IsFalse(LeitorPdfTeste.ExtrairTexto(path).Contains(MarcaCancelada));
        }

        [TestMethod]
        public void Cancelada_DuasVias_MarcaEmCadaPagina()
        {
            var model = CriarViewModelTipo2();
            model.TipoEmissao = FormaEmissao.ContingenciaFSDA;
            model.ProtocoloAutorizacao = null;
            model.IsCancelled = true;

            var paginas = TextoPorPagina(GerarPdfETexto(model, "Cancelada_DuasVias.pdf"));

            Assert.AreEqual(2, paginas.Count);
            foreach (var pagina in paginas)
                Assert.AreEqual(1, Regex.Matches(pagina, MarcaCancelada).Count, "Cada via traz a marca uma vez.");
        }

        [TestMethod]
        public void Cancelada_MarcaEmFaixaPropriaAbaixoDoCabecalho_CabeNaLargura()
        {
            var model = CriarViewModelTipo2();
            model.IsCancelled = true;

            var path = GerarPdfETexto(model, "Cancelada_Posicao.pdf");

            var textos = LeitorPdfTeste.TextosDaPagina(path);
            var marca = textos.Find(t => t.Text.Contains(MarcaCancelada));
            Assert.IsNotNull(marca, "A marca precisa estar na página.");
            Assert.AreEqual(MarcaCancelada, marca.Text.Trim(), "A marca fica numa linha só dela, sem texto ao lado.");
            Assert.IsTrue(marca.Box.Value.Left >= 15 && marca.Box.Value.Right <= 265,
                $"A marca sai da largura útil do cupom: {marca.Box.Value.Left} a {marca.Box.Value.Right}.");

            var outros = textos.FindAll(t => t != marca && !string.IsNullOrWhiteSpace(t.Text));
            Assert.IsFalse(outros.Exists(t => t.Box.Value.IntersectsWith(marca.Box.Value)),
                "A marca não pode cobrir nenhum outro texto.");
            Assert.IsTrue(marca.Box.Value.Top > LeitorPdfTeste.TopoDoTexto(path, "DANFE Simplificado Tipo 2"),
                "A marca fica abaixo do título.");
            Assert.IsTrue(marca.Box.Value.Bottom < LeitorPdfTeste.TopoDoTexto(path, "DESCRIÇÃO"),
                "A marca fica acima dos produtos.");
        }

        [TestMethod]
        public void Cancelada_PaginaCresceAAlturaDaMarca()
        {
            var normal = CriarViewModelTipo2();
            var cancelada = CriarViewModelTipo2();
            cancelada.IsCancelled = true;

            float AlturaDaPagina(string path)
            {
                using (var file = new PdfFile(path))
                    return (float)file.Document.Pages[0].Size.Height;
            }

            var diferenca = AlturaDaPagina(GerarPdfETexto(cancelada, "Cancelada_Altura.pdf"))
                - AlturaDaPagina(GerarPdfETexto(normal, "NaoCancelada_Altura.pdf"));

            Assert.AreEqual(30f, diferenca, 0.01f, "A página estimada cresce a faixa da marca, para os blocos de baixo não saírem da página.");
        }

        [TestMethod]
        public void Cancelada_ComTodosOsBlocos_ConteudoCabeNaPagina()
        {
            var model = CriarViewModelTipo2();
            model.IsCancelled = true;
            model.TipoEmissao = FormaEmissao.ContingenciaFSDA;
            model.ProtocoloAutorizacao = null;
            model.TipoAmbiente = 2;
            model.QrCode = "https://www.nfe.fazenda.gov.br/portal/consultaRecaptcha.aspx?p=35260607952851000109550010001234561000123459|3|1|1|ABCD";
            model.InformacoesComplementares = new string('X', 300);
            for (int i = 2; i <= 30; i++)
                model.Produtos.Add(new ProdutoViewModel { Codigo = i.ToString(), Descricao = $"Produto {i}", Quantidade = 1, Unidade = "UN", ValorUnitario = 1, ValorTotal = 1 });

            var path = GerarPdfETexto(model, "Cancelada_TodosOsBlocos.pdf");

            using (var file = new PdfFile(path))
            {
                var extractor = new TextExtractor();
                foreach (var page in file.Document.Pages)
                {
                    var altura = page.Size.Height;
                    foreach (var pair in extractor.Extract(page))
                        foreach (var textString in pair.Value)
                            Assert.IsTrue(textString.Box.Value.Bottom <= altura,
                                $"'{textString.Text}' sai da página ({textString.Box.Value.Bottom} > {altura}).");
                }
            }
        }
    }
}
