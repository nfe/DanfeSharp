using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DanfeSharp.Blocos;
using DanfeSharp.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using org.pdfclown.tools;
using PdfFile = org.pdfclown.files.File;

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
        private const string Completo = "v4_DanfeCompleto.xml";
        private const string ComLocalEntrega = "v4_ComLocalEntrega.xml";
        private const string RevendaMais = "v4_RevendaMaisDemo.xml";
        private const string Minimo = "v4_DanfeMinimo.xml"; // 1 produto
        private const int ManterDoXml = -1;

        private static DanfeViewModel Modelo(string fixture, int duplicatas, int formasPagamento,
            Orientacao orientacao = Orientacao.Retrato, bool leiauteReformaTributaria = false)
        {
            var m = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine("Xml", "NFe", "v4.00", fixture));
            m.Orientacao = orientacao;
            m.UsarLeiauteReformaTributaria = leiauteReformaTributaria;

            if (duplicatas != ManterDoXml)
            {
                m.Duplicatas = Enumerable.Range(1, duplicatas)
                    .Select(i => new DuplicataViewModel { Numero = $"DUP{i:000}", Valor = 10, Vecimento = new DateTime(2026, 12, 15) })
                    .ToList();
            }

            if (formasPagamento != ManterDoXml)
            {
                m.Pagamento = new List<PagamentoViewModel>
                {
                    new PagamentoViewModel
                    {
                        DetalhePagamento = Enumerable.Range(1, formasPagamento)
                            .Select(i => new DetalheViewModel { FormaPagamento = FormaPagamento.fpOutro, Descricao = $"PAG{i:000}", Valor = i })
                            .ToList()
                    }
                };
            }

            return m;
        }

        private static DanfeViewModel Modelo(int duplicatas, int formasPagamento,
            Orientacao orientacao = Orientacao.Retrato, bool leiauteReformaTributaria = false) =>
            Modelo(Completo, duplicatas, formasPagamento, orientacao, leiauteReformaTributaria);

        private static int Contar<T>(IEnumerable<BlocoBase> blocos) =>
            blocos.SelectMany(b => b.MainVerticalStack.Drawables.OfType<FlexibleLine>())
                  .SelectMany(l => l.Elementos)
                  .OfType<T>()
                  .Count();

        /// <summary>Gera o DANFE e devolve o texto de cada folha, na ordem do desenho.</summary>
        private static List<string> GerarETextoPorFolha(Danfe danfe)
        {
            danfe.Gerar();

            using (var pdf = new MemoryStream())
            {
                danfe.Salvar(pdf);
                pdf.Position = 0;

                using (var file = new PdfFile(new org.pdfclown.bytes.Stream(pdf)))
                {
                    var extractor = new TextExtractor();
                    return file.Document.Pages
                        .Select(page => string.Join("\n", extractor.Extract(page).SelectMany(par => par.Value).Select(s => s.Text)))
                        .ToList();
                }
            }
        }

        private static List<string> Ocorrencias(IEnumerable<string> folhas, string prefixo) =>
            folhas.SelectMany(f => System.Text.RegularExpressions.Regex.Matches(f, prefixo + @"\d{3}").Cast<System.Text.RegularExpressions.Match>())
                  .Select(m => m.Value)
                  .ToList();

        [TestMethod]
        public void Quadros_que_cabem_ficam_no_leiaute_padrao()
        {
            using (var danfe = new Danfe(Modelo(duplicatas: 10, formasPagamento: 3)))
            {
                var continuacoes = LayoutPrimeiraFolha.Ajustar(danfe, 0, out _);

                Assert.AreEqual(0, continuacoes.Count);
                Assert.IsFalse(danfe._Blocos.OfType<BlocoDuplicataFatura>().Single().Compacto);
            }
        }

        /// <summary>
        /// Cenário 3 da #60 na faixa em que a tabela só tem os cabeçalhos: o DANFE continua com a
        /// tabela vazia na folha 1, como antes, e os produtos seguem na folha 2.
        /// </summary>
        [TestMethod]
        public void Tabela_so_com_cabecalhos_continua_na_primeira_folha()
        {
            using (var danfe = new Danfe(Modelo(RevendaMais, ManterDoXml, ManterDoXml, Orientacao.Paisagem)))
            {
                var folhas = GerarETextoPorFolha(danfe);

                StringAssert.Contains(folhas[0].ToUpperInvariant(), "DADOS DOS PRODUTOS");
                Assert.IsFalse(danfe._Blocos.OfType<BlocoDuplicataFatura>().Single().Compacto);
            }
        }

        [DataTestMethod]
        [DataRow(Completo, Orientacao.Retrato, false, 1)]
        [DataRow(Completo, Orientacao.Retrato, false, 0)]
        [DataRow(Completo, Orientacao.Paisagem, false, 1)]
        [DataRow(Completo, Orientacao.Paisagem, true, 0)]
        [DataRow(ComLocalEntrega, Orientacao.Retrato, true, 1)]
        [DataRow(ComLocalEntrega, Orientacao.Paisagem, false, 1)]
        public void Medicao_sem_desenhar_bate_com_a_altura_desenhada(string fixture, Orientacao orientacao, bool rtc, int canhotos)
        {
            var modelo = Modelo(fixture, ManterDoXml, ManterDoXml, orientacao, rtc);
            modelo.QuantidadeCanhotos = canhotos;

            using (var danfe = new Danfe(modelo))
            {
                danfe.Gerar();

                // Depois do Gerar: os quadros já têm logo, QR Code e o encaixe que foram desenhados.
                Assert.AreEqual(danfe.Paginas[0].RetanguloCorpo.Height, DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe), 0.01);
            }
        }

        [DataTestMethod]
        [DataRow(Orientacao.Retrato, 6)]
        [DataRow(Orientacao.Paisagem, 7)]
        public void Setenta_e_duas_duplicatas_usam_o_leiaute_compacto(Orientacao orientacao, int porLinha)
        {
            using (var danfe = new Danfe(Modelo(duplicatas: 72, formasPagamento: 3, orientacao)))
            {
                Assert.IsTrue(DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe) < 0, "o cenário precisa estourar no leiaute padrão");

                var continuacoes = LayoutPrimeiraFolha.Ajustar(danfe, 0, out _);
                var duplicatas = danfe._Blocos.OfType<BlocoDuplicataFatura>().Single();

                Assert.IsTrue(duplicatas.Compacto);
                Assert.AreEqual(porLinha, duplicatas.MainVerticalStack.Drawables.OfType<FlexibleLine>().First().Elementos.OfType<Duplicata>().Count());
                Assert.AreEqual(72, Contar<Duplicata>(danfe._Blocos) + Contar<Duplicata>(continuacoes));
                Assert.IsTrue(DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe) >= 0);
            }
        }

        [TestMethod]
        public void Altura_da_duplicata_compacta_tem_tres_linhas_e_a_padrao_duas()
        {
            using (var danfe = new Danfe(Modelo(duplicatas: 1, formasPagamento: 1)))
            {
                var estilo = danfe.EstiloPadrao;
                var dados = new DuplicataViewModel { Numero = "1", Valor = 1, Vecimento = new DateTime(2026, 12, 15) };

                var padrao = new Duplicata(estilo, dados);
                var compacta = new Duplicata(estilo, dados, compacto: true);
                float paddings = estilo.PaddingSuperior + estilo.PaddingInferior;

                Assert.AreEqual(2 * padrao.FonteB.AlturaLinha + paddings, padrao.Height, 0.001);
                Assert.AreEqual(3 * compacta.FonteB.AlturaLinha + paddings, compacta.Height, 0.001);
            }
        }

        /// <summary>
        /// Com 1 duplicata, o compacto (3 linhas de texto) é mais alto que o padrão: não é usado,
        /// e os quadros mudam de folha inteiros. É o caso de emissão em paisagem com o leiaute da
        /// Reforma Tributária e local de entrega, que saía sobreposto.
        /// </summary>
        [TestMethod]
        public void Emissao_em_paisagem_com_reforma_e_local_de_entrega_nao_sobrepoe()
        {
            using (var danfe = new Danfe(Modelo(ComLocalEntrega, ManterDoXml, ManterDoXml, Orientacao.Paisagem, leiauteReformaTributaria: true)))
            {
                Assert.IsTrue(DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe) < 0, "o cenário precisa estourar");

                var folhas = GerarETextoPorFolha(danfe);

                Assert.IsTrue(danfe.Paginas.All(p => p.RetanguloCorpo.Height >= 0));
                Assert.AreEqual(0, danfe.Continuacoes.Count);
                Assert.IsFalse(danfe._Blocos.OfType<BlocoDuplicataFatura>().Any(b => b.Compacto));
                StringAssert.Contains(folhas[1].ToUpperInvariant(), "FATURA / DUPLICATA");

                // Limite físico (nfe/DanfeSharp#63): mesmo sem duplicatas e pagamento, a folha 1 não
                // tem altura para os cabeçalhos da tabela. Os produtos começam na folha 2.
                Assert.IsFalse(folhas[0].ToUpperInvariant().Contains("DADOS DOS PRODUTOS"));
                StringAssert.Contains(folhas[1].ToUpperInvariant(), "DADOS DOS PRODUTOS");
            }
        }

        [TestMethod]
        public void Compacto_so_e_usado_quando_fica_mais_baixo()
        {
            using (var danfe = new Danfe(Modelo(ComLocalEntrega, ManterDoXml, ManterDoXml, Orientacao.Paisagem, leiauteReformaTributaria: true)))
            {
                var continuacoes = LayoutPrimeiraFolha.Ajustar(danfe, 0, out _);

                var duplicatas = danfe._Blocos.Concat(continuacoes)
                    .SelectMany(b => b.MainVerticalStack.Drawables.OfType<FlexibleLine>())
                    .SelectMany(l => l.Elementos.OfType<Duplicata>())
                    .ToList();
                Assert.AreEqual(1, duplicatas.Count);
                Assert.IsFalse(duplicatas.Single().Compacto, "com 1 duplicata o compacto é mais alto e não deve ser usado");
            }
        }

        [TestMethod]
        public void Quadro_que_sai_inteiro_deixa_a_primeira_folha_e_mantem_o_titulo()
        {
            using (var danfe = new Danfe(Modelo(duplicatas: 120, formasPagamento: 100)))
            {
                var continuacoes = LayoutPrimeiraFolha.Ajustar(danfe, 0, out _);

                Assert.AreEqual(120, Contar<Duplicata>(danfe._Blocos) + Contar<Duplicata>(continuacoes));
                Assert.AreEqual(100, Contar<PagamentoDetalhe>(danfe._Blocos) + Contar<PagamentoDetalhe>(continuacoes));

                Assert.IsFalse(danfe._Blocos.OfType<BlocoDuplicataFatura>().Any(), "as duplicatas saem inteiras da folha 1");
                Assert.AreEqual("Fatura / Duplicata", continuacoes[0].Titulo);
                Assert.AreEqual("Forma de Pagamento" + BlocoContinuacao.SufixoContinuacao, continuacoes[1].Titulo);

                // A parte que fica para a folha seguinte ganha o sufixo.
                continuacoes[0].Dividir(continuacoes[0].MainVerticalStack.Drawables[0].Height + continuacoes[0].MainVerticalStack.Drawables[1].Height, aoMenosUmaLinha: false);
                Assert.AreEqual("Fatura / Duplicata" + BlocoContinuacao.SufixoContinuacao, continuacoes[0].Titulo);
            }
        }

        [DataTestMethod]
        [DataRow(Completo, 120, 100, Orientacao.Retrato, false)]
        [DataRow(Completo, 120, 10, Orientacao.Retrato, true)]
        public void Produtos_comecam_na_primeira_folha_quando_linhas_mudam_de_folha(string fixture, int duplicatas, int formasPagamento, Orientacao orientacao, bool rtc)
        {
            using (var danfe = new Danfe(Modelo(fixture, duplicatas, formasPagamento, orientacao, rtc)))
            {
                var folhas = GerarETextoPorFolha(danfe);

                StringAssert.Contains(folhas[0].ToUpperInvariant(), "DADOS DOS PRODUTOS");
                StringAssert.Contains(folhas[0], "PROD-1");
            }
        }

        /// <summary>
        /// Com poucos produtos, a tabela termina na folha 1: as folhas seguintes trazem só o
        /// emitente e as continuações, sem um quadro de produtos vazio.
        /// </summary>
        [DataTestMethod]
        [DataRow(120, 100, Orientacao.Retrato, false)]
        [DataRow(120, 100, Orientacao.Paisagem, true)]
        [DataRow(96, 3, Orientacao.Retrato, false)]
        [DataRow(0, 100, Orientacao.Retrato, false)]
        public void Folhas_so_de_continuacao_nao_redesenham_a_tabela(int duplicatas, int formasPagamento, Orientacao orientacao, bool rtc)
        {
            using (var danfe = new Danfe(Modelo(Minimo, duplicatas, formasPagamento, orientacao, rtc)))
            {
                var folhas = GerarETextoPorFolha(danfe);

                Assert.IsTrue(folhas.Count > 1, "o cenário precisa de continuação");
                StringAssert.Contains(folhas[0].ToUpperInvariant(), "DADOS DOS PRODUTOS");
                Assert.IsFalse(folhas.Skip(1).Any(f => f.ToUpperInvariant().Contains("DADOS DOS PRODUTOS")));
            }
        }

        /// <summary>
        /// Área da marca d'água nas folhas encaixadas (spec danfe-cancelled-watermark): folha 1 com
        /// pouca altura livre vai para a folha inteira; folhas com continuação, abaixo do emitente.
        /// </summary>
        [DataTestMethod]
        [DataRow(120, 100, Orientacao.Retrato)]
        [DataRow(120, 100, Orientacao.Paisagem)]
        public void Marca_dagua_nas_folhas_encaixadas_fica_abaixo_dos_quadros_ou_na_folha_inteira(int duplicatas, int formasPagamento, Orientacao orientacao)
        {
            var modelo = Modelo(duplicatas, formasPagamento, orientacao, leiauteReformaTributaria: true);
            modelo.TipoAmbiente = 2;

            using (var danfe = new Danfe(modelo))
            {
                GerarETextoPorFolha(danfe);
                var folhaInteira = danfe.Paginas[0].Retangulo.InflatedRetangle(modelo.Margem);

                Assert.IsTrue(danfe.PrimeiraFolhaEncaixada);
                var primeira = danfe.Paginas[0];
                Assert.AreEqual(primeira.RetanguloCorpo.Height >= 30F ? primeira.RetanguloCorpo : folhaInteira, primeira.RetanguloAviso);

                var segunda = danfe.Paginas[1];
                Assert.AreEqual(folhaInteira.Bottom, segunda.RetanguloAviso.Bottom, 0.01);
                Assert.IsTrue(segunda.RetanguloAviso.Height < folhaInteira.Height, "na folha com continuação a marca começa abaixo do emitente");
            }
        }

        [DataTestMethod]
        [DataRow(60)]
        [DataRow(65)]
        public void Marca_dagua_na_folha_encaixada_so_pelo_compacto(int duplicatas)
        {
            var modelo = Modelo(duplicatas, formasPagamento: 3);
            modelo.TipoAmbiente = 2;

            using (var danfe = new Danfe(modelo))
            {
                GerarETextoPorFolha(danfe);
                var primeira = danfe.Paginas[0];
                var folhaInteira = primeira.Retangulo.InflatedRetangle(modelo.Margem);

                Assert.IsTrue(danfe.PrimeiraFolhaEncaixada);
                Assert.IsTrue(danfe._Blocos.OfType<BlocoDuplicataFatura>().Single().Compacto);
                Assert.AreEqual(primeira.RetanguloCorpo.Height >= 30F ? primeira.RetanguloCorpo : folhaInteira, primeira.RetanguloAviso);
            }
        }

        [DataTestMethod]
        [DataRow(10, true, false)]
        [DataRow(10, false, true)]
        [DataRow(45, true, false)]
        [DataRow(45, false, true)]
        public void Marca_dagua_em_danfe_que_cabe_fica_na_area_da_tabela(int duplicatas, bool homologacao, bool cancelada)
        {
            var modelo = Modelo(duplicatas, formasPagamento: 3);
            modelo.TipoAmbiente = homologacao ? 2 : 1;
            modelo.IsCancelled = cancelada;

            using (var danfe = new Danfe(modelo))
            {
                GerarETextoPorFolha(danfe);

                Assert.IsFalse(danfe.PrimeiraFolhaEncaixada);
                Assert.IsTrue(danfe.Paginas.All(p => p.RetanguloAviso == p.RetanguloCorpo), "a marca fica na área da tabela, como antes");
            }
        }

        [TestMethod]
        public void Continuacao_parcial_mantem_a_ordem_e_o_titulo()
        {
            using (var danfe = new Danfe(Modelo(duplicatas: 120, formasPagamento: 3)))
            {
                var continuacao = LayoutPrimeiraFolha.Ajustar(danfe, 0, out _).Single();

                Assert.AreEqual("Fatura / Duplicata" + BlocoContinuacao.SufixoContinuacao, continuacao.Titulo);

                var numeros = danfe._Blocos.Concat(new BlocoBase[] { continuacao })
                    .SelectMany(b => b.MainVerticalStack.Drawables.OfType<FlexibleLine>())
                    .SelectMany(l => l.Elementos.OfType<Duplicata>())
                    .Select(d => d.ViewModel.Numero)
                    .ToList();
                CollectionAssert.AreEqual(Enumerable.Range(1, 120).Select(i => $"DUP{i:000}").ToList(), numeros);
            }
        }

        [TestMethod]
        public void Dividir_leva_as_linhas_que_cabem_e_deixa_o_resto_com_titulo_de_continuacao()
        {
            using (var danfe = new Danfe(Modelo(duplicatas: 120, formasPagamento: 3)))
            {
                var continuacao = LayoutPrimeiraFolha.Ajustar(danfe, 0, out _).Single();
                int total = continuacao.QuantidadeLinhas;
                float cabecalho = continuacao.MainVerticalStack.Drawables[0].Height;
                float linha = continuacao.MainVerticalStack.Drawables[1].Height;

                var parte = continuacao.Dividir(cabecalho + 2.5F * linha, aoMenosUmaLinha: false);

                Assert.AreEqual(2, parte.QuantidadeLinhas);
                Assert.AreEqual(total - 2, continuacao.QuantidadeLinhas);
                Assert.IsTrue(continuacao.Titulo.EndsWith(BlocoContinuacao.SufixoContinuacao));
                Assert.IsNull(continuacao.Dividir(cabecalho, aoMenosUmaLinha: false));
                Assert.AreEqual(1, continuacao.Dividir(cabecalho, aoMenosUmaLinha: true).QuantidadeLinhas);
            }
        }

        /// <summary>
        /// O critério de aceite pelo PDF: cada duplicata e cada forma de pagamento aparece uma vez,
        /// na ordem, e nenhuma folha fica com quadros sobrepostos.
        /// </summary>
        [DataTestMethod]
        [DataRow(Completo, 120, 100, Orientacao.Retrato, false)]
        [DataRow(Completo, 120, 100, Orientacao.Paisagem, false)]
        [DataRow(Completo, 0, 100, Orientacao.Paisagem, true)]
        [DataRow(Completo, 120, 10, Orientacao.Retrato, true)]
        [DataRow(Minimo, 120, 100, Orientacao.Retrato, false)]
        [DataRow(Minimo, 120, 100, Orientacao.Paisagem, false)]
        [DataRow(Minimo, 120, 100, Orientacao.Retrato, true)]
        [DataRow(Minimo, 120, 100, Orientacao.Paisagem, true)]
        [DataRow(Minimo, 96, 3, Orientacao.Retrato, false)]
        [DataRow(Minimo, 0, 100, Orientacao.Retrato, false)]
        public void Pdf_traz_todas_as_linhas_uma_vez_e_na_ordem(string fixture, int duplicatas, int formasPagamento, Orientacao orientacao, bool rtc)
        {
            using (var danfe = new Danfe(Modelo(fixture, duplicatas, formasPagamento, orientacao, rtc)))
            {
                var folhas = GerarETextoPorFolha(danfe);

                CollectionAssert.AreEqual(Enumerable.Range(1, duplicatas).Select(i => $"DUP{i:000}").ToList(), Ocorrencias(folhas, "DUP"));
                CollectionAssert.AreEqual(Enumerable.Range(1, formasPagamento).Select(i => $"PAG{i:000}").ToList(), Ocorrencias(folhas, "PAG"));
                Assert.IsTrue(danfe.Paginas.All(p => p.RetanguloCorpo.Height >= 0), "quadros sobrepostos em alguma folha");
                Assert.AreEqual(0, danfe.Continuacoes.Count, "continuação não desenhada");
            }
        }

        [TestMethod]
        public void Sem_produtos_gera_a_primeira_folha_com_a_tabela_vazia()
        {
            var modelo = Modelo(Minimo, 3, 1);
            modelo.Produtos = new List<ProdutoViewModel>();

            using (var danfe = new Danfe(modelo))
            {
                var folhas = GerarETextoPorFolha(danfe);

                Assert.AreEqual(1, folhas.Count);
                StringAssert.Contains(folhas[0].ToUpperInvariant(), "DADOS DOS PRODUTOS");
            }
        }

        [DataTestMethod]
        [DataRow(true, false)]
        [DataRow(false, true)]
        public void Marca_dagua_em_folha_de_continuacao_nao_lanca(bool homologacao, bool cancelada)
        {
            var modelo = Modelo(duplicatas: 120, formasPagamento: 100, Orientacao.Paisagem, leiauteReformaTributaria: true);
            modelo.TipoAmbiente = homologacao ? 2 : 1;
            modelo.IsCancelled = cancelada;

            using (var danfe = new Danfe(modelo))
            {
                var folhas = GerarETextoPorFolha(danfe);
                var marca = homologacao ? "SEM VALOR FISCAL" : "DOCUMENTO CANCELADO";

                Assert.IsTrue(folhas.All(f => f.Contains(marca)), "toda folha tem a marca d'água");
                Assert.IsTrue(danfe.Paginas.All(p => p.RetanguloAviso.Height >= 30F));
            }
        }

        /// <summary>
        /// Resíduo (nfe/DanfeSharp#63): quadros fixos que não cabem nem sem duplicatas e
        /// pagamentos. O DANFE continua sendo gerado, também com marca d'água.
        /// </summary>
        [TestMethod]
        public void Quadros_fixos_maiores_que_a_folha_nao_impedem_o_danfe()
        {
            var modelo = Modelo(ComLocalEntrega, ManterDoXml, ManterDoXml, Orientacao.Paisagem, leiauteReformaTributaria: true);
            modelo.LocalRetirada = modelo.LocalEntrega;
            modelo.TipoAmbiente = 2;
            modelo.InformacoesComplementares = string.Concat(Enumerable.Repeat("Informação complementar longa. ", 80));

            using (var danfe = new Danfe(modelo))
            using (var pdf = new MemoryStream())
            {
                danfe.Gerar();
                danfe.Salvar(pdf);

                Assert.IsTrue(pdf.Length > 0);
                Assert.AreEqual(0, danfe.Continuacoes.Count);
            }
        }

        /// <summary>
        /// O DANFE da emissão não pode deixar de ser gerado: nenhuma combinação lança exceção,
        /// nenhuma folha fica com quadros sobrepostos e toda continuação é desenhada.
        /// </summary>
        [DataTestMethod]
        [DataRow(0, 0, Orientacao.Retrato, false)]
        [DataRow(10, 3, Orientacao.Retrato, true)]
        [DataRow(72, 3, Orientacao.Retrato, false)]
        [DataRow(72, 3, Orientacao.Paisagem, true)]
        [DataRow(96, 3, Orientacao.Retrato, false)]
        [DataRow(96, 3, Orientacao.Paisagem, false)]
        [DataRow(120, 10, Orientacao.Paisagem, true)]
        [DataRow(120, 100, Orientacao.Retrato, true)]
        [DataRow(120, 100, Orientacao.Paisagem, true)]
        [DataRow(0, 100, Orientacao.Retrato, false)]
        [DataRow(0, 100, Orientacao.Paisagem, true)]
        public void Gera_o_danfe_sem_sobreposicao(int duplicatas, int formasPagamento, Orientacao orientacao, bool rtc)
        {
            using (var danfe = new Danfe(Modelo(duplicatas, formasPagamento, orientacao, rtc)))
            using (var pdf = new MemoryStream())
            {
                danfe.Gerar();
                danfe.Salvar(pdf);

                Assert.IsTrue(danfe.Paginas.All(p => p.RetanguloCorpo.Height >= 0), "quadros sobrepostos em alguma folha");
                Assert.AreEqual(0, danfe.Continuacoes.Count, "continuação não desenhada");
                Assert.IsTrue(pdf.Length > 0);
            }
        }
    }
}
