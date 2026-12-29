using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using DanfeSharp.Esquemas.NFe;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Test
{
    /// <summary>
    /// Geração de vários DANFEs ao mesmo tempo (nfe/DanfeSharp#61).
    /// A falha só ocorre nos primeiros documentos do processo, enquanto o cache estático do PDF Clown está vazio.
    /// Por isso cada rodada usa um AppDomain novo, com os campos estáticos ainda não inicializados.
    /// </summary>
    [TestClass]
    public class GeracaoParalelaTests
    {
        private const int Rodadas = 20;
        private const int Threads = 16;
        private const string ChaveErros = "Erros";
        private const string ChaveVersoes = "Versoes";

        [TestMethod]
        public void PrimeirosDanfesDoProcesso_EmParalelo_SaoGeradosSemErro()
        {
            for (var rodada = 0; rodada < Rodadas; rodada++)
            {
                var dominio = AppDomain.CreateDomain("GeracaoParalela" + rodada, null, AppDomain.CurrentDomain.SetupInformation);

                try
                {
                    dominio.DoCallBack(GerarEmParalelo);
                    Assert.AreEqual(String.Empty, (string)dominio.GetData(ChaveErros), "Rodada " + rodada);
                }
                finally
                {
                    AppDomain.Unload(dominio);
                }
            }
        }

        [TestMethod]
        public void CacheDeVersoesDoPdfClown_FicaCompleto_AoCriarOPrimeiroDanfe()
        {
            var dominio = AppDomain.CreateDomain("CacheDeVersoes", null, AppDomain.CurrentDomain.SetupInformation);

            try
            {
                dominio.DoCallBack(CriarDanfeELerCache);
                var versoes = (string[])dominio.GetData(ChaveVersoes);
                CollectionAssert.IsSubsetOf(new[] { "1.0", "1.1", "1.2", "1.3", "1.4", "1.5", "1.6", "1.7" }, versoes);
            }
            finally
            {
                AppDomain.Unload(dominio);
            }
        }

        private static void CriarDanfeELerCache()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.TipoEmissao = FormaEmissao.Normal;

            using (new Danfe(model))
            {
                var campo = typeof(org.pdfclown.Version).GetField("versions", BindingFlags.NonPublic | BindingFlags.Static);
                var cache = (IDictionary<string, org.pdfclown.Version>)campo.GetValue(null);
                AppDomain.CurrentDomain.SetData(ChaveVersoes, cache.Keys.ToArray());
            }
        }

        private static void GerarEmParalelo()
        {
            var erros = new List<string>();

            using (var largada = new Barrier(Threads))
            {
                var threads = Enumerable.Range(0, Threads).Select(_ => new Thread(() =>
                {
                    try
                    {
                        var model = FabricaFake.DanfeViewModel_1();
                        model.TipoEmissao = FormaEmissao.Normal;
                        largada.SignalAndWait();

                        using (var danfe = new Danfe(model))
                        using (var stream = new MemoryStream())
                        {
                            danfe.Gerar();
                            danfe.Salvar(stream);
                        }
                    }
                    catch (Exception e)
                    {
                        lock (erros) erros.Add(e.ToString());
                    }
                })).ToList();

                threads.ForEach(t => t.Start());
                threads.ForEach(t => t.Join());
            }

            AppDomain.CurrentDomain.SetData(ChaveErros, String.Join(Environment.NewLine, erros));
        }
    }
}
