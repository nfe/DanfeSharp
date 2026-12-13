using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using org.pdfclown.documents.contents;
using PdfFile = org.pdfclown.files.File;

namespace DanfeSharp.Test
{
    /// <summary>
    /// Texto longo de infCpl e infAdFisco no DANFE Simplificado Tipo 2 (nfe/DanfeSharp#70): a quebra segue a largura
    /// medida na fonte, entre palavras, e cada linha cabe na largura útil do cupom (15 a 265 pt).
    /// See openspec/specs/danfe-simplificado-tipo-2/spec.md
    /// </summary>
    public partial class DanfeSimplificadoTipo2Tests
    {
        private const float MargemEsquerdaUtil = 15f;
        private const float MargemDireitaUtil = 265f;

        // Palavras de tamanhos variados ("PAL0001a", "PAL0002aa", ...), até passar de minimoCaracteres.
        private static string TextoComPalavras(string prefixo, int minimoCaracteres)
        {
            var sb = new StringBuilder();
            for (int i = 1; sb.Length < minimoCaracteres; i++)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(prefixo).Append(i.ToString("D4")).Append(new string('a', i % 7));
            }
            return sb.ToString();
        }

        private static List<ITextString> TextosCom(string path, string trecho) =>
            LeitorPdfTeste.TextosDaPagina(path).Where(t => t.Text.Contains(trecho)).ToList();

        private static float AlturaPagina(string path)
        {
            using (var file = new PdfFile(path))
                return (float)file.Document.Pages[0].Size.Height;
        }

        private static void AssertDentroDaLarguraUtil(IEnumerable<ITextString> linhas)
        {
            foreach (var linha in linhas)
            {
                var box = linha.Box.Value;
                Assert.IsTrue(box.Left >= MargemEsquerdaUtil && box.Right <= MargemDireitaUtil,
                    $"A linha sai da largura útil do cupom ({box.Left:0.0} a {box.Right:0.0} pt): '{linha.Text}'.");
            }
        }

        private static string SemEspacos(string s) => Regex.Replace(s, @"\s", "");

        [TestMethod]
        public void TextoLongo_InfCpl2000Caracteres_CadaLinhaCabeNaLarguraUtil()
        {
            var model = CriarViewModelTipo2();
            model.InformacoesComplementares = TextoComPalavras("PAL", 2000);

            var linhas = TextosCom(GerarPdfETexto(model, "TextoLongo_InfCpl.pdf"), "PAL");

            Assert.IsTrue(linhas.Count > 1, "O texto longo precisa ocupar mais de uma linha.");
            AssertDentroDaLarguraUtil(linhas);
        }

        [TestMethod]
        public void TextoLongo_InfCpl2000Caracteres_ConteudoInteiroEPalavraNaoPartida()
        {
            var model = CriarViewModelTipo2();
            var texto = TextoComPalavras("PAL", 2000);
            model.InformacoesComplementares = texto;

            var linhas = TextosCom(GerarPdfETexto(model, "TextoLongo_InfCplConteudo.pdf"), "PAL")
                .OrderBy(t => t.Box.Value.Top).Select(t => t.Text).ToList();

            Assert.AreEqual(SemEspacos(texto), SemEspacos(string.Concat(linhas)), "O texto impresso precisa ser o infCpl inteiro, na ordem.");
            foreach (var palavra in texto.Split(' '))
                Assert.IsTrue(linhas.Any(l => l.Split(' ').Contains(palavra)),
                    $"A palavra '{palavra}' cabe numa linha e não pode ser partida.");
        }

        [TestMethod]
        public void TextoLongo_PalavraMaiorQueALinha_QuebraDentroDaPalavraSemSairDaLargura()
        {
            var model = CriarViewModelTipo2();
            var palavra = "W" + new string('W', 199);
            model.InformacoesComplementares = palavra;

            var linhas = TextosCom(GerarPdfETexto(model, "TextoLongo_PalavraGigante.pdf"), "W")
                .OrderBy(t => t.Box.Value.Top).ToList();

            Assert.IsTrue(linhas.Count > 1, "A palavra maior que a linha precisa ser quebrada.");
            AssertDentroDaLarguraUtil(linhas);
            Assert.AreEqual(palavra, SemEspacos(string.Concat(linhas.Select(l => l.Text))));
        }

        [TestMethod]
        public void TextoLongo_LinhaComKerning_CabeNaLarguraUtil()
        {
            // O PDFClown centraliza pela largura com kerning e desenha sem kerning: em "XXXX" as duas diferem em
            // 35 pt por linha, e a linha centralizada sairia à direita da largura útil.
            var model = CriarViewModelTipo2();
            model.InformacoesComplementares = new string('X', 300);

            var linhas = TextosCom(GerarPdfETexto(model, "TextoLongo_Kerning.pdf"), "XXX");

            Assert.IsTrue(linhas.Count > 1);
            AssertDentroDaLarguraUtil(linhas);
        }

        [TestMethod]
        public void TextoLongo_InfAdFisco_CadaLinhaCabeEConteudoInteiro()
        {
            var model = CriarViewModelTipo2();
            var texto = TextoComPalavras("FSC", 1200);
            model.InformacoesAdicionaisFisco = texto;

            var linhas = TextosCom(GerarPdfETexto(model, "TextoLongo_InfAdFisco.pdf"), "FSC")
                .OrderBy(t => t.Box.Value.Top).ToList();

            Assert.IsTrue(linhas.Count > 1);
            AssertDentroDaLarguraUtil(linhas);
            Assert.AreEqual(SemEspacos(texto), SemEspacos(string.Concat(linhas.Select(l => l.Text))));
        }

        [TestMethod]
        public void TextoLongo_AlturaDaPaginaAcompanhaAsLinhasDesenhadas()
        {
            var semTexto = CriarViewModelTipo2();
            semTexto.InformacoesComplementares = null;
            var comTexto = CriarViewModelTipo2();
            comTexto.InformacoesComplementares = TextoComPalavras("PAL", 2000);

            var pathCom = GerarPdfETexto(comTexto, "TextoLongo_Altura.pdf");
            var linhasDesenhadas = TextosCom(pathCom, "PAL").Count;

            var diferenca = AlturaPagina(pathCom) - AlturaPagina(GerarPdfETexto(semTexto, "TextoLongo_AlturaSemTexto.pdf"));

            Assert.AreEqual(10f + 10f * linhasDesenhadas, diferenca, 0.01f,
                "A altura estimada usa a mesma quebra do desenho: 10 pt por linha desenhada, mais a folga.");
            foreach (var t in LeitorPdfTeste.TextosDaPagina(pathCom))
                Assert.IsTrue(t.Box.Value.Bottom <= AlturaPagina(pathCom), $"'{t.Text}' sai da página.");
        }
    }
}
