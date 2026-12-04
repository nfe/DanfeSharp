using System.Collections.Generic;
using System.Drawing;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using org.pdfclown.documents.contents;
using org.pdfclown.documents.contents.objects;
using org.pdfclown.tools;
using PdfFile = org.pdfclown.files.File;

namespace DanfeSharp.Test
{
    /// <summary>
    /// Leitura dos PDFs gerados nos testes: texto, posição de um trecho e as barras do código de barras.
    /// Coordenadas de cima para baixo, em pontos, como as caixas do <see cref="TextExtractor"/>.
    /// </summary>
    internal static class LeitorPdfTeste
    {
        /// <summary>Texto de todas as páginas, uma string extraída por linha.</summary>
        public static string ExtrairTexto(string pdfPath)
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

        /// <summary>Strings de texto da primeira página, com caixa e estilo de cada caractere.</summary>
        public static List<ITextString> TextosDaPagina(string pdfPath)
        {
            var textos = new List<ITextString>();
            using (var file = new PdfFile(pdfPath))
            {
                foreach (var pair in new TextExtractor().Extract(file.Document.Pages[0]))
                {
                    textos.AddRange(pair.Value);
                }
            }
            return textos;
        }

        /// <summary>Topo, a partir do alto da primeira página, da primeira string que contém o trecho.</summary>
        public static float TopoDoTexto(string pdfPath, string trecho)
        {
            foreach (var textString in TextosDaPagina(pdfPath))
            {
                if (textString.Text.Contains(trecho))
                    return textString.Box.Value.Top;
            }
            throw new AssertFailedException($"Texto '{trecho}' não encontrado no PDF.");
        }

        /// <summary>
        /// Retângulos estreitos (largura menor que <paramref name="larguraMaxima"/> pontos) da primeira página: as barras
        /// desenhadas pelo <c>Barcode128C</c>.
        /// </summary>
        public static List<RectangleF> BarrasVerticais(string pdfPath, float larguraMaxima = 3F)
        {
            var barras = new List<RectangleF>();
            using (var file = new PdfFile(pdfPath))
            {
                var page = file.Document.Pages[0];
                Coletar(new ContentScanner(page), page.Size.Height, larguraMaxima, barras);
            }
            return barras;
        }

        private static void Coletar(ContentScanner nivel, float alturaPagina, float larguraMaxima, List<RectangleF> barras)
        {
            while (nivel.MoveNext())
            {
                if (nivel.Current is CompositeObject)
                {
                    Coletar(nivel.ChildLevel, alturaPagina, larguraMaxima, barras);
                }
                else if (nivel.Current is DrawRectangle retangulo)
                {
                    var a = nivel.State.UserToDeviceSpace(new PointF((float)retangulo.X, (float)retangulo.Y));
                    var b = nivel.State.UserToDeviceSpace(new PointF((float)(retangulo.X + retangulo.Width), (float)(retangulo.Y + retangulo.Height)));
                    var esquerda = System.Math.Min(a.X, b.X);
                    var largura = System.Math.Abs(b.X - a.X);
                    // UserToDeviceSpace é de baixo para cima; o topo é a altura da página menos o maior Y.
                    var topo = alturaPagina - System.Math.Max(a.Y, b.Y);
                    var altura = System.Math.Abs(b.Y - a.Y);
                    if (largura > 0 && largura < larguraMaxima)
                        barras.Add(new RectangleF(esquerda, topo, largura, altura));
                }
            }
        }
    }
}
