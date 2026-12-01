using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DanfeSharp.Blocos;
using DanfeSharp.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Test
{
    /// <summary>
    /// Quadros da primeira folha sem sobreposição (nfe/DanfeSharp#60). Muitas duplicatas ou
    /// formas de pagamento faziam os quadros do topo invadirem os do rodapé, sem erro. Agora as
    /// duplicatas passam ao leiaute compacto e, se ainda não couber, as linhas excedentes seguem
    /// em quadros de continuação nas folhas seguintes. O DANFE nunca deixa de ser gerado.
    /// </summary>
    [TestClass]
    public class LayoutPrimeiraFolhaTests
    {
        private static DanfeViewModel Modelo(int duplicatas, int formasPagamento,
            Orientacao orientacao = Orientacao.Retrato, bool leiauteReformaTributaria = false)
        {
            var m = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine("Xml", "NFe", "v4.00", "v4_DanfeCompleto.xml"));
            m.Orientacao = orientacao;
            m.UsarLeiauteReformaTributaria = leiauteReformaTributaria;

            m.Duplicatas = Enumerable.Range(1, duplicatas)
                .Select(i => new DuplicataViewModel { Numero = i.ToString("000"), Valor = 10, Vecimento = new DateTime(2026, 12, 15) })
                .ToList();

            m.Pagamento = new List<PagamentoViewModel>
            {
                new PagamentoViewModel
                {
                    DetalhePagamento = Enumerable.Range(1, formasPagamento)
                        .Select(i => new DetalheViewModel { FormaPagamento = FormaPagamento.fpDinheiro, Valor = i })
                        .ToList()
                }
            };

            return m;
        }

        private static int Contar<T>(IEnumerable<BlocoBase> blocos) =>
            blocos.SelectMany(b => b.MainVerticalStack.Drawables.OfType<FlexibleLine>())
                  .SelectMany(l => l.Elementos)
                  .OfType<T>()
                  .Count();

        [TestMethod]
        public void Quadros_que_cabem_ficam_no_leiaute_padrao()
        {
            using (var danfe = new Danfe(Modelo(duplicatas: 10, formasPagamento: 3)))
            {
                var continuacoes = LayoutPrimeiraFolha.Ajustar(danfe);

                Assert.AreEqual(0, continuacoes.Count);
                Assert.IsFalse(danfe._Blocos.OfType<BlocoDuplicataFatura>().Single().Compacto);
            }
        }

        [TestMethod]
        [DataRow(Orientacao.Retrato, 1)]
        [DataRow(Orientacao.Retrato, 0)]
        [DataRow(Orientacao.Paisagem, 1)]
        [DataRow(Orientacao.Paisagem, 0)]
        public void Medicao_sem_desenhar_bate_com_a_altura_desenhada(Orientacao orientacao, int canhotos)
        {
            var modelo = Modelo(duplicatas: 10, formasPagamento: 3, orientacao);
            modelo.QuantidadeCanhotos = canhotos;

            using (var danfe = new Danfe(modelo))
            {
                float medida = DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe);
                danfe.Gerar();

                Assert.AreEqual(danfe.Paginas[0].RetanguloCorpo.Height, medida, 0.01);
            }
        }

        [TestMethod]
        public void Setenta_e_duas_duplicatas_usam_o_leiaute_compacto_sem_continuacao()
        {
            using (var danfe = new Danfe(Modelo(duplicatas: 72, formasPagamento: 3)))
            {
                Assert.IsTrue(DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe) < 0, "o cenário precisa estourar no leiaute padrão");

                var continuacoes = LayoutPrimeiraFolha.Ajustar(danfe);

                Assert.AreEqual(0, continuacoes.Count);
                Assert.IsTrue(danfe._Blocos.OfType<BlocoDuplicataFatura>().Single().Compacto);
                Assert.AreEqual(72, Contar<Duplicata>(danfe._Blocos));
                Assert.IsTrue(DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe) >= 0);
            }
        }

        [TestMethod]
        public void Excedente_segue_em_continuacao_sem_perder_nenhuma_linha()
        {
            using (var danfe = new Danfe(Modelo(duplicatas: 120, formasPagamento: 100)))
            {
                var continuacoes = LayoutPrimeiraFolha.Ajustar(danfe);

                Assert.IsTrue(continuacoes.Count > 0);
                Assert.IsTrue(DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe) >= 0);
                Assert.AreEqual(120, Contar<Duplicata>(danfe._Blocos) + Contar<Duplicata>(continuacoes));
                Assert.AreEqual(100, Contar<PagamentoDetalhe>(danfe._Blocos) + Contar<PagamentoDetalhe>(continuacoes));
            }
        }

        [TestMethod]
        public void Continuacao_parcial_mantem_a_ordem_e_o_titulo()
        {
            using (var danfe = new Danfe(Modelo(duplicatas: 120, formasPagamento: 3)))
            {
                var continuacoes = LayoutPrimeiraFolha.Ajustar(danfe);

                var continuacao = continuacoes.Single();
                Assert.AreEqual("Fatura / Duplicata" + LayoutPrimeiraFolha.SufixoContinuacao, continuacao.Titulo);

                var numeros = danfe._Blocos.Concat(new BlocoBase[] { continuacao })
                    .SelectMany(b => b.MainVerticalStack.Drawables.OfType<FlexibleLine>())
                    .SelectMany(l => l.Elementos.OfType<Duplicata>())
                    .Select(d => d.ViewModel.Numero)
                    .ToList();
                CollectionAssert.AreEqual(Enumerable.Range(1, 120).Select(i => i.ToString("000")).ToList(), numeros);
            }
        }

        /// <summary>
        /// O DANFE da emissão não pode deixar de ser gerado: nenhuma combinação lança exceção,
        /// a primeira folha não fica com quadros sobrepostos e toda continuação é desenhada.
        /// </summary>
        [TestMethod]
        [DataRow(0, 0)]
        [DataRow(10, 3)]
        [DataRow(72, 3)]
        [DataRow(96, 3)]
        [DataRow(120, 10)]
        [DataRow(120, 100)]
        [DataRow(0, 100)]
        public void Gera_o_danfe_em_todas_as_combinacoes(int duplicatas, int formasPagamento)
        {
            foreach (var orientacao in new[] { Orientacao.Retrato, Orientacao.Paisagem })
            foreach (var leiauteReformaTributaria in new[] { false, true })
            {
                var cenario = $"{duplicatas} dup, {formasPagamento} pag, {orientacao}, RTC={leiauteReformaTributaria}";

                using (var danfe = new Danfe(Modelo(duplicatas, formasPagamento, orientacao, leiauteReformaTributaria)))
                using (var pdf = new MemoryStream())
                {
                    danfe.Gerar();
                    danfe.Salvar(pdf);

                    Assert.IsTrue(danfe.Paginas[0].RetanguloCorpo.Height >= 0, $"quadros sobrepostos na folha 1: {cenario}");
                    Assert.AreEqual(0, danfe.Continuacoes.Count, $"continuação não desenhada: {cenario}");
                    Assert.IsTrue(pdf.Length > 0, cenario);
                }
            }
        }
    }
}
