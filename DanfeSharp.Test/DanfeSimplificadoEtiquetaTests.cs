using System;
using System.IO;
using System.Text;
using DanfeSharp.Esquemas.NFe;
using DanfeSharp.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using org.pdfclown.tools;
using PdfFile = org.pdfclown.files.File;

namespace DanfeSharp.Test
{
    /// <summary>
    /// Testes do DANFE Simplificado – Etiqueta (NT 2020.004 v1.10, tpImp=3).
    /// See openspec/specs/danfe-simplificado-etiqueta/spec.md
    /// </summary>
    [TestClass]
    public class DanfeSimplificadoEtiquetaTests
    {
        private const float MmParaPonto = 72F / 25.4F;

        public readonly string OutputDirectory = Path.Combine("Output", "SimplificadoEtiqueta");

        public DanfeSimplificadoEtiquetaTests()
        {
            if (!Directory.Exists(OutputDirectory))
                Directory.CreateDirectory(OutputDirectory);
        }

        private static DanfeViewModel CriarViewModelEtiqueta()
        {
            var m = new DanfeViewModel
            {
                NfNumero = 123456,
                NfSerie = 1,
                TipoNF = 1,
                ChaveAcesso = "35260607952851000109550010001234561000123459",
                TipoAmbiente = 1,
                TipoEmissao = FormaEmissao.Normal,
                ProtocoloAutorizacao = "135260000012345 01/07/2026 10:30:00",
                DataHoraEmissao = new DateTime(2026, 7, 1, 10, 15, 0),
                Emitente = new EmpresaViewModel
                {
                    CnpjCpf = "07952851000109",
                    RazaoSocial = "Loja Virtual Tupã Ltda",
                    Ie = "111222333444",
                    EnderecoUf = "SP"
                },
                Destinatario = new EmpresaViewModel
                {
                    CnpjCpf = "12345678909",
                    RazaoSocial = "João da Silva",
                    EnderecoUf = "RJ"
                }
            };

            m.CalculoImposto.ValorTotalNota = 1234.56;

            return m;
        }

        private string GerarPdf(DanfeViewModel model, string outFileName)
        {
            var pdfPath = Path.Combine(OutputDirectory, outFileName);
            using (var danfe = new DanfeSimplificadoEtiqueta(model))
            {
                danfe.Gerar();
                danfe.Salvar(pdfPath);
            }
            return pdfPath;
        }

        private static string ExtrairTextoPdf(string pdfPath)
        {
            var sb = new StringBuilder();
            using (var file = new PdfFile(pdfPath))
            {
                var extractor = new TextExtractor();
                foreach (var page in file.Document.Pages)
                {
                    foreach (var pair in extractor.Extract(page))
                    {
                        foreach (var textString in pair.Value)
                        {
                            sb.AppendLine(textString.Text);
                        }
                    }
                }
            }
            return sb.ToString();
        }

        private static float TopoDoTexto(string pdfPath, string trecho)
        {
            using (var file = new PdfFile(pdfPath))
            {
                var extractor = new TextExtractor();
                foreach (var pair in extractor.Extract(file.Document.Pages[0]))
                {
                    foreach (var textString in pair.Value)
                    {
                        if (textString.Text.Contains(trecho))
                            return textString.Box.Value.Top;
                    }
                }
            }
            throw new AssertFailedException($"Texto '{trecho}' não encontrado no PDF.");
        }

        [TestMethod]
        public void Etiqueta_TrazTodosOsCamposObrigatoriosDaNt()
        {
            var texto = ExtrairTextoPdf(GerarPdf(CriarViewModelEtiqueta(), "CamposObrigatorios.pdf"));

            StringAssert.Contains(texto, "DANFE SIMPLIFICADO - ETIQUETA");
            StringAssert.Contains(texto, "Loja Virtual Tupã Ltda");
            StringAssert.Contains(texto, "07.952.851/0001-09");
            StringAssert.Contains(texto, "111222333444");
            StringAssert.Contains(texto, "SP");
            StringAssert.Contains(texto, "1 - SAÍDA");
            StringAssert.Contains(texto, "000.123.456");
            StringAssert.Contains(texto, "01/07/2026");
            StringAssert.Contains(texto, "João da Silva");
            StringAssert.Contains(texto, "123.456.789-09");
            StringAssert.Contains(texto, "RJ");
            StringAssert.Contains(texto, "3526 0607 9528 5100 0109 5500 1000 1234 5610 0012 3459");
            StringAssert.Contains(texto, "135260000012345 01/07/2026 10:30:00");
        }

        [TestMethod]
        public void Etiqueta_TitulosDosCamposEmMaiusculas()
        {
            var texto = ExtrairTextoPdf(GerarPdf(CriarViewModelEtiqueta(), "Titulos.pdf"));

            StringAssert.Contains(texto, "EMITENTE");
            StringAssert.Contains(texto, "INSCRIÇÃO ESTADUAL");
            StringAssert.Contains(texto, "TIPO DE OPERAÇÃO");
            StringAssert.Contains(texto, "DATA DE EMISSÃO");
            StringAssert.Contains(texto, "DESTINATÁRIO");
            StringAssert.Contains(texto, "CHAVE DE ACESSO");
            StringAssert.Contains(texto, "PROTOCOLO DE AUTORIZAÇÃO DE USO");
        }

        [TestMethod]
        public void Etiqueta_ImprimeValorTotal()
        {
            var texto = ExtrairTextoPdf(GerarPdf(CriarViewModelEtiqueta(), "ValorTotal.pdf"));

            StringAssert.Contains(texto, "VALOR TOTAL DA NF-E");
            StringAssert.Contains(texto, "R$ 1.234,56");
        }

        [TestMethod]
        public void Etiqueta_PaginaUnicaDe100x150mm()
        {
            var path = GerarPdf(CriarViewModelEtiqueta(), "Tamanho.pdf");

            using (var file = new PdfFile(path))
            {
                Assert.AreEqual(1, file.Document.Pages.Count);
                var size = file.Document.Pages[0].Size;
                Assert.AreEqual(100 * MmParaPonto, size.Width, 1F);
                Assert.AreEqual(150 * MmParaPonto, size.Height, 1F);
            }
        }

        [TestMethod]
        public void Etiqueta_OperacaoDeEntrada()
        {
            var model = CriarViewModelEtiqueta();
            model.TipoNF = 0;

            var texto = ExtrairTextoPdf(GerarPdf(model, "Entrada.pdf"));

            StringAssert.Contains(texto, "0 - ENTRADA");
            Assert.IsFalse(texto.Contains("1 - SAÍDA"));
        }

        [TestMethod]
        public void Etiqueta_DestinatarioSemIe_GeraSemErroESemIe()
        {
            var model = CriarViewModelEtiqueta();
            model.Destinatario.Ie = null;

            var texto = ExtrairTextoPdf(GerarPdf(model, "DestinatarioSemIe.pdf"));

            StringAssert.Contains(texto, "João da Silva");
            Assert.IsFalse(texto.Contains("ISENTO"));
        }

        [TestMethod]
        public void Etiqueta_DestinatarioComIe_ImprimeIe()
        {
            var model = CriarViewModelEtiqueta();
            model.Destinatario.CnpjCpf = "11222333000181";
            model.Destinatario.Ie = "987654321";

            var texto = ExtrairTextoPdf(GerarPdf(model, "DestinatarioComIe.pdf"));

            StringAssert.Contains(texto, "11.222.333/0001-81");
            StringAssert.Contains(texto, "987654321");
        }

        [TestMethod]
        public void Etiqueta_Contingencia_ImprimeTextoDaContingencia()
        {
            var model = CriarViewModelEtiqueta();
            model.TipoEmissao = FormaEmissao.ContingenciaDPEC;
            model.ProtocoloAutorizacao = null;
            model.ContingenciaDataHora = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.FromHours(-3));
            model.ContingenciaJustificativa = "SEFAZ fora do ar";

            var texto = ExtrairTextoPdf(GerarPdf(model, "Contingencia.pdf"));

            StringAssert.Contains(texto, "DADOS DA CONTINGÊNCIA");
            StringAssert.Contains(texto, "CONTINGÊNCIA DPEC");
            StringAssert.Contains(texto, "SEFAZ fora do ar");
        }

        [TestMethod]
        public void Etiqueta_EmissaoNormal_NaoImprimeQuadroDeContingencia()
        {
            var texto = ExtrairTextoPdf(GerarPdf(CriarViewModelEtiqueta(), "SemContingencia.pdf"));

            Assert.IsFalse(texto.Contains("DADOS DA CONTINGÊNCIA"));
        }

        [TestMethod]
        public void Etiqueta_Homologacao_ImprimeSemValorFiscal()
        {
            var model = CriarViewModelEtiqueta();
            model.TipoAmbiente = 2;

            var texto = ExtrairTextoPdf(GerarPdf(model, "Homologacao.pdf"));

            StringAssert.Contains(texto, "SEM VALOR FISCAL");
            StringAssert.Contains(texto, "AMBIENTE DE HOMOLOGAÇÃO");
        }

        [TestMethod]
        public void Etiqueta_Producao_NaoImprimeSemValorFiscal()
        {
            var texto = ExtrairTextoPdf(GerarPdf(CriarViewModelEtiqueta(), "Producao.pdf"));

            Assert.IsFalse(texto.Contains("SEM VALOR FISCAL"));
        }

        [TestMethod]
        public void Etiqueta_Homologacao_MarcaDaguaFicaAbaixoDoCodigoDeBarras()
        {
            var model = CriarViewModelEtiqueta();
            model.TipoAmbiente = 2;

            var path = GerarPdf(model, "HomologacaoPosicao.pdf");

            Assert.IsTrue(TopoDoTexto(path, "SEM VALOR FISCAL") > TopoDoTexto(path, "Impresso com DanfeSharp"),
                "A marca d'água não pode cobrir o código de barras.");
        }

        [TestMethod]
        public void Etiqueta_Cancelada_ImprimeDocumentoCancelado()
        {
            var model = CriarViewModelEtiqueta();
            model.IsCancelled = true;

            var texto = ExtrairTextoPdf(GerarPdf(model, "Cancelada.pdf"));

            StringAssert.Contains(texto, "CANCELADO");
            Assert.IsFalse(texto.Contains("SEM VALOR FISCAL"));
        }

        [TestMethod]
        public void Etiqueta_HomologacaoCancelada_ImprimeAsDuasMarcasSemSobrepor()
        {
            var model = CriarViewModelEtiqueta();
            model.TipoAmbiente = 2;
            model.IsCancelled = true;

            var path = GerarPdf(model, "HomologacaoCancelada.pdf");

            var topoHomologacao = TopoDoTexto(path, "SEM VALOR FISCAL");
            var topoCancelada = TopoDoTexto(path, "CANCELADO");
            Assert.IsTrue(topoCancelada - topoHomologacao > 10, "As duas marcas d'água precisam ficar em faixas diferentes.");
        }

        [TestMethod]
        public void Etiqueta_RazaoSocialLonga_GeraSemExcecao()
        {
            var model = CriarViewModelEtiqueta();
            model.Emitente.RazaoSocial = new string('A', 120);
            model.Destinatario.RazaoSocial = new string('B', 120);

            var path = GerarPdf(model, "RazaoSocialLonga.pdf");

            Assert.IsTrue(new FileInfo(path).Length > 0);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void Etiqueta_SemChaveDeAcesso_LancaArgumentException()
        {
            var model = CriarViewModelEtiqueta();
            model.ChaveAcesso = null;

            using (new DanfeSimplificadoEtiqueta(model)) { }
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void Etiqueta_ViewModelNulo_LancaArgumentNullException()
        {
            using (new DanfeSimplificadoEtiqueta(null)) { }
        }

        [TestMethod]
        [ExpectedException(typeof(InvalidOperationException))]
        public void Etiqueta_GerarDuasVezes_LancaInvalidOperationException()
        {
            using (var danfe = new DanfeSimplificadoEtiqueta(CriarViewModelEtiqueta()))
            {
                danfe.Gerar();
                danfe.Gerar();
            }
        }
    }
}
