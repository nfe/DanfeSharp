using DanfeSharp.Graphics;
using DanfeSharp.Modelo;
using org.pdfclown.documents.contents.composition;
using System.Collections.Generic;
using System.Drawing;
using pcf = org.pdfclown.documents.contents.fonts;

namespace DanfeSharp.Blocos.SimplificadoTipo2
{
    /// <summary>
    /// Divisões VIII/IX (NT 2026.003) — mensagem fiscal (infAdFisco) e mensagem do
    /// contribuinte (infCpl + tributos aproximados da Lei 12.741/2012).
    /// </summary>
    internal class BlocoMensagensT2 : ElementoBase
    {
        /// <summary>Tamanho da fonte do infAdFisco e do infCpl, em pt.</summary>
        internal const float TamanhoFonteTexto = 7;

        /// <summary>
        /// Largura máxima de cada linha, em pt: a largura útil do cupom (de 15 a 265, a das linhas tracejadas entre as
        /// divisões) menos 5 pt de cada lado. A folga absorve o desvio da centralização do PDFClown, que mede com
        /// kerning (ver <see cref="MostrarLinha"/>).
        /// </summary>
        internal const float LarguraMaximaLinha = 240;

        /// <summary>Centro horizontal do cupom e limites da largura útil, em pt.</summary>
        private const float Centro = 140, MargemEsquerda = 15, MargemDireita = 265;

        /// <summary>Altura de cada linha de texto, em pt.</summary>
        internal const float AlturaLinhaTexto = 10;

        /// <summary>
        /// Quebra o texto pela largura medida na fonte (nfe/DanfeSharp#70): entre palavras quando cabem, dentro da
        /// palavra só quando ela sozinha passa da largura máxima. É a única regra de quebra: o desenho e a altura estimada
        /// da página (<see cref="DanfeSimplificadoTipo2"/>) usam as mesmas linhas.
        /// </summary>
        internal static IList<string> QuebrarLinhas(pcf.Font fonte, string texto)
        {
            var bloco = new TextBlock(texto, new Fonte(fonte, TamanhoFonteTexto)) { Width = LarguraMaximaLinha.ToMm() };
            _ = bloco.Height;
            return bloco.Lines;
        }

        /// <summary>Altura que o texto ocupa no bloco, em pt: uma linha de folga mais uma por linha quebrada.</summary>
        internal static float AlturaTexto(pcf.Font fonte, string texto) =>
            AlturaLinhaTexto + AlturaLinhaTexto * QuebrarLinhas(fonte, texto).Count;

        public BlocoMensagensT2(DanfeViewModel viewModel, Estilo estilo, PrimitiveComposer primitiveComposer, float y) : base(estilo)
        {
            Y_NFC = y;

            primitiveComposer.BeginLocalState();

            if (!string.IsNullOrWhiteSpace(viewModel.InformacoesAdicionaisFisco))
            {
                primitiveComposer.SetFont(estilo.FonteCampoConteudo.FonteInterna, TamanhoFonteTexto);
                MostrarTextoQuebrado(primitiveComposer, estilo.FonteCampoConteudo.FonteInterna, viewModel.InformacoesAdicionaisFisco);
            }

            if (viewModel.CalculoImposto.ValorAproximadoTributos > 0)
            {
                primitiveComposer.SetFont(estilo.FonteCampoConteudoNegrito.FonteInterna, 7);

                Y_NFC += 10;
                primitiveComposer.ShowText($"CONFORME LEI 12.741/2012 o valor aproximado dos tributos é {viewModel.CalculoImposto.ValorAproximadoTributos.Formatar()}", new PointF(140, Y_NFC), XAlignmentEnum.Center, YAlignmentEnum.Middle, 0);

                // Discriminação por ente só quando informada: o XML não a traz, e imprimir "é " sem
                // valor confunde o consumidor.
                if (viewModel.CalculoImposto.ValorAproximadoTributosFederais.HasValue)
                {
                    Y_NFC += 10;
                    primitiveComposer.ShowText($"O valor aproximado dos tributos Federais é {viewModel.CalculoImposto.ValorAproximadoTributosFederais.Formatar()}", new PointF(140, Y_NFC), XAlignmentEnum.Center, YAlignmentEnum.Middle, 0);
                }

                if (viewModel.CalculoImposto.ValorAproximadoTributosEstaduais.HasValue)
                {
                    Y_NFC += 10;
                    primitiveComposer.ShowText($"O valor aproximado dos tributos Estaduais é {viewModel.CalculoImposto.ValorAproximadoTributosEstaduais.Formatar()}", new PointF(140, Y_NFC), XAlignmentEnum.Center, YAlignmentEnum.Middle, 0);
                }
            }

            if (!string.IsNullOrWhiteSpace(viewModel.InformacoesComplementares))
            {
                primitiveComposer.SetFont(estilo.FonteCampoConteudo.FonteInterna, TamanhoFonteTexto);
                MostrarTextoQuebrado(primitiveComposer, estilo.FonteCampoConteudo.FonteInterna, viewModel.InformacoesComplementares);
            }

            primitiveComposer.End();
        }

        private void MostrarTextoQuebrado(PrimitiveComposer primitiveComposer, pcf.Font fonte, string texto)
        {
            foreach (var linha in QuebrarLinhas(fonte, texto))
            {
                Y_NFC += AlturaLinhaTexto;
                MostrarLinha(primitiveComposer, fonte, linha);
            }
        }

        // O PDFClown centraliza pela largura com kerning, mas desenha sem kerning (Tj). Em linha com muito kerning
        // ("XXXX") o texto desenhado passa à direita do centro e sairia da largura útil. Só nesse caso a linha é
        // posicionada pela largura desenhada; a linha que já cabe fica onde sempre ficou.
        private void MostrarLinha(PrimitiveComposer primitiveComposer, pcf.Font fonte, string linha)
        {
            var larguraDesenhada = (float)fonte.GetWidth(linha, TamanhoFonteTexto);
            var inicioCentralizado = Centro - (float)fonte.GetKernedWidth(linha, TamanhoFonteTexto) / 2;

            if (inicioCentralizado >= MargemEsquerda && inicioCentralizado + larguraDesenhada <= MargemDireita)
                primitiveComposer.ShowText(linha, new PointF(Centro, Y_NFC), XAlignmentEnum.Center, YAlignmentEnum.Middle, 0);
            else
                primitiveComposer.ShowText(linha, new PointF(Centro - larguraDesenhada / 2, Y_NFC), XAlignmentEnum.Left, YAlignmentEnum.Middle, 0);
        }
    }
}
