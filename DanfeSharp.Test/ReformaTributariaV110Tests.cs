using System.IO;
using System.Linq;
using System.Text;
using DanfeSharp.Blocos;
using DanfeSharp.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Test
{
    /// <summary>
    /// NT 2026.010 v1.10: "Valor Total da Nota" com o vNFTot (4.11), monofasia no item (4.4) e alíquota específica do
    /// Imposto Seletivo (4.5), lidos do XML e impressos no quadro de produtos.
    /// </summary>
    [TestClass]
    public class ReformaTributariaV110Tests
    {
        private const string IbsCbsMonoAdRem =
            "<IBSCBS><CST>620</CST><cClassTrib>620001</cClassTrib><gIBSCBSMono>" +
            "<gIBSMonoAdRem><gMonoPadrao><qBCMono>1000.0000</qBCMono><adRemIBS>0.1000</adRemIBS><vIBSMono>100.00</vIBSMono></gMonoPadrao>" +
            "<gMonoReten><qBCMonoReten>200.0000</qBCMonoReten><adRemIBSReten>0.1000</adRemIBSReten><vIBSMonoReten>20.00</vIBSMonoReten></gMonoReten></gIBSMonoAdRem>" +
            "<gCBSMonoAdRem><gMonoPadrao><qBCMono>1000.0000</qBCMono><adRemCBS>0.9000</adRemCBS><vCBSMono>900.00</vCBSMono></gMonoPadrao>" +
            "<gMonoReten><qBCMonoReten>200.0000</qBCMonoReten><adRemCBSReten>0.9000</adRemCBSReten><vCBSMonoReten>180.00</vCBSMonoReten></gMonoReten></gCBSMonoAdRem>" +
            "<vTotIBSMonoItem>100.00</vTotIBSMonoItem><vTotCBSMonoItem>1080.00</vTotCBSMonoItem></gIBSCBSMono></IBSCBS>";

        private const string IbsCbsMonoAdValorem =
            "<IBSCBS><CST>620</CST><cClassTrib>620001</cClassTrib><gIBSCBSMono>" +
            "<gIBSMonoAdValorem><gMonoPadrao><vBCMono>500.00</vBCMono><pAliqMonoUF>0.1000</pAliqMonoUF><vIBSMonoUF>0.50</vIBSMonoUF>" +
            "<pAliqMonoMun>0.0500</pAliqMonoMun><vIBSMonoMun>0.25</vIBSMonoMun><vIBSMono>0.75</vIBSMono></gMonoPadrao>" +
            "<gMonoReten><vBCMonoReten>100.00</vBCMonoReten><pAliqMonoReten>0.1000</pAliqMonoReten><vIBSMonoReten>0.10</vIBSMonoReten></gMonoReten></gIBSMonoAdValorem>" +
            "<gCBSMonoAdValorem><gMonoPadrao><vBCMono>500.00</vBCMono><pAliqMonoCBS>0.9000</pAliqMonoCBS><vCBSMono>4.50</vCBSMono></gMonoPadrao>" +
            "<gMonoReten><vBCMonoReten>100.00</vBCMonoReten><pAliqMonoReten>0.9000</pAliqMonoReten><vCBSMonoReten>0.90</vCBSMonoReten></gMonoReten></gCBSMonoAdValorem>" +
            "<vTotIBSMonoItem>0.85</vTotIBSMonoItem><vTotCBSMonoItem>4.50</vTotCBSMonoItem></gIBSCBSMono></IBSCBS>";

        private const string IsPercentualEEspecifico =
            "<IS><CSTIS>000</CSTIS><cClassTribIS>000001</cClassTribIS><vBCIS>1000.00</vBCIS><pIS>10.0000</pIS>" +
            "<adRemIS>1.5000</adRemIS><uTrib>LT</uTrib><qTrib>200.0000</qTrib><vIS>400.00</vIS></IS>";

        [TestMethod]
        public void TotalDaNota_ComVNFTot_LeiauteRtcMostraVNFTot()
        {
            var model = Criar(total: "<vNFTot>1010.00</vNFTot>");

            Assert.AreEqual(1010, model.CalculoImposto.ValorTotalNotaComTributos);
            Assert.AreEqual(1010, model.CalculoImposto.ValorTotalNotaReformaTributaria);
            Assert.AreEqual(1000, model.CalculoImposto.ValorTotalNota, "o vNF continua no leiaute anterior");
        }

        [TestMethod]
        public void TotalDaNota_SemVNFTot_LeiauteRtcMostraVNF()
        {
            var model = Criar();

            Assert.IsNull(model.CalculoImposto.ValorTotalNotaComTributos);
            Assert.AreEqual(1000, model.CalculoImposto.ValorTotalNotaReformaTributaria);
        }

        [TestMethod]
        public void TotalDaNota_ComVNFTot_PdfRtcImprimeVNFTotEAnteriorImprimeVNF()
        {
            var textoRtc = TextoDoPdf(Criar(total: "<vNFTot>1010.00</vNFTot>"), leiauteReformaTributaria: true);
            var textoAnterior = TextoDoPdf(Criar(total: "<vNFTot>1010.00</vNFTot>"), leiauteReformaTributaria: false);

            StringAssert.Contains(textoRtc, "1.010,00");
            Assert.IsFalse(textoAnterior.Contains("1.010,00"), "o leiaute anterior não muda");
        }

        [TestMethod]
        public void Monofasia_AdRem_BaseQuantitativaEAliquotaPorUnidadeSemPercentual()
        {
            var item = Criar(itemImposto: IbsCbsMonoAdRem).Produtos.Single();

            Assert.IsTrue(item.PossuiReformaTributaria);
            Assert.IsNull(item.AliquotaIbsUF, "a monofasia substitui as alíquotas gerais");
            CollectionAssert.AreEqual(
                new[] { "ICMS 1.000,00 / IBS MONO 1.000 UN", "IBS MONO RETEN 200 UN / CBS MONO 1.000 UN", "CBS MONO RETEN 200 UN" },
                LinhasTributosReformaTributaria.Bases(item).ToArray());
            CollectionAssert.AreEqual(
                new[] { "ICMS 18,00% / IBS MONO 0,10/UN", "IBS MONO RETEN 0,10/UN / CBS MONO 0,90/UN", "CBS MONO RETEN 0,90/UN" },
                LinhasTributosReformaTributaria.Aliquotas(item).ToArray());
            CollectionAssert.AreEqual(
                new[] { "ICMS 180,00 / IBS MONO 100,00", "IBS MONO RETEN 20,00 / CBS MONO 900,00", "CBS MONO RETEN 180,00" },
                LinhasTributosReformaTributaria.Valores(item).ToArray());
        }

        [TestMethod]
        public void Monofasia_AdValorem_BaseEmValorEAliquotaPercentual()
        {
            var item = Criar(itemImposto: IbsCbsMonoAdValorem).Produtos.Single();

            CollectionAssert.AreEqual(
                new[] { "ICMS 18,00% / IBS UF MONO 0,10%", "IBS MUN MONO 0,05% / IBS MONO RETEN 0,10%", "CBS MONO 0,90% / CBS MONO RETEN 0,90%" },
                LinhasTributosReformaTributaria.Aliquotas(item).ToArray());
            CollectionAssert.AreEqual(
                new[] { "ICMS 180,00 / IBS UF MONO 0,50", "IBS MUN MONO 0,25 / IBS MONO RETEN 0,10", "CBS MONO 4,50 / CBS MONO RETEN 0,90" },
                LinhasTributosReformaTributaria.Valores(item).ToArray());
            StringAssert.StartsWith(LinhasTributosReformaTributaria.Bases(item).First(), "ICMS 1.000,00 / IBS UF MONO 500,00");
        }

        [TestMethod]
        public void ImpostoSeletivo_PercentualEEspecifico_AliquotasSeparadas()
        {
            var item = Criar(itemImposto: IsPercentualEEspecifico).Produtos.Single();

            Assert.AreEqual(1.5, item.AliquotaEspecificaIS);
            Assert.AreEqual("LT", item.UnidadeTributavelIS);
            Assert.AreEqual(200, item.QuantidadeTributavelIS);
            CollectionAssert.AreEqual(
                new[] { "ICMS 1.000,00 / IS 1.000,00", "IS 200 LT" },
                LinhasTributosReformaTributaria.Bases(item).ToArray());
            CollectionAssert.AreEqual(
                new[] { "ICMS 18,00% / IS 10,00%", "IS 1,50/LT" },
                LinhasTributosReformaTributaria.Aliquotas(item).ToArray());
            CollectionAssert.AreEqual(
                new[] { "ICMS 180,00 / IS 400,00" },
                LinhasTributosReformaTributaria.Valores(item).ToArray(), "vIS é o total do item");
        }

        [TestMethod]
        public void ImpostoSeletivo_SoPercentual_NaoInventaAliquotaEspecifica()
        {
            var item = Criar(itemImposto: "<IS><CSTIS>000</CSTIS><cClassTribIS>000001</cClassTribIS><vBCIS>1000.00</vBCIS><pIS>2.0000</pIS><vIS>20.00</vIS></IS>")
                .Produtos.Single();

            Assert.IsNull(item.AliquotaEspecificaIS);
            Assert.IsNull(item.UnidadeTributavelIS);
            CollectionAssert.AreEqual(new[] { "ICMS 18,00% / IS 2,00%" }, LinhasTributosReformaTributaria.Aliquotas(item).ToArray());
        }

        [TestMethod]
        public void AliquotaAdRem_SemUnidade_DizPorUnidadeSemInventarUnidade()
        {
            var p = new ProdutoViewModel();
            p.TributosMonofasicos.Add(new TributoMonofasicoItem("IBS MONO", 10, 0.1, 1, adRem: true));

            Assert.IsTrue(p.PossuiReformaTributaria, "só a monofasia já marca o item da reforma");

            CollectionAssert.AreEqual(new[] { "IBS MONO 0,10 por unidade" }, LinhasTributosReformaTributaria.Aliquotas(p).ToArray());
            CollectionAssert.AreEqual(new[] { "IBS MONO 10" }, LinhasTributosReformaTributaria.Bases(p).ToArray());
        }

        private static DanfeViewModel Criar(string itemImposto = "", string total = "") =>
            DanfeViewModelCreator.CriarDeArquivoXml(new MemoryStream(Encoding.UTF8.GetBytes(ReformaTributariaTests.Xml(itemImposto, total))));

        private static string TextoDoPdf(DanfeViewModel model, bool leiauteReformaTributaria)
        {
            model.UsarLeiauteReformaTributaria = leiauteReformaTributaria;
            var pdf = Path.Combine(Path.GetTempPath(), $"danfe-v110-{System.Guid.NewGuid():N}.pdf");
            try
            {
                using (var danfe = new Danfe(model))
                {
                    danfe.Gerar();
                    danfe.Salvar(pdf);
                }
                return LeitorPdfTeste.ExtrairTexto(pdf);
            }
            finally
            {
                File.Delete(pdf);
            }
        }
    }
}
