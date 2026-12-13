using DanfeSharp.Modelo;
using org.pdfclown.documents.contents.colorSpaces;
using org.pdfclown.documents.contents.composition;
using System.Drawing;

namespace DanfeSharp.Blocos.SimplificadoTipo2
{
    /// <summary>
    /// Marca "DOCUMENTO CANCELADO" da NF-e cancelada (nfe/DanfeSharp#68), logo abaixo do cabeçalho de cada via.
    /// Mesmo critério do DANFE retrato e da etiqueta (nfe/DanfeSharp#60): <see cref="DanfeViewModel.IsCancelled"/>
    /// ou cStat 101. O cupom não tem área livre para uma marca d'água sem cobrir dados, por isso a marca ocupa uma
    /// faixa própria, como as mensagens da Divisão VIII. Não renderiza nada quando a nota não está cancelada.
    /// </summary>
    internal class BlocoCancelamentoT2 : ElementoBase
    {
        internal const float Altura = 30;
        private const int StatusCancelada = 101;
        private const float TamanhoFonte = 18;

        public BlocoCancelamentoT2(DanfeViewModel viewModel, Estilo estilo, PrimitiveComposer primitiveComposer, float y) : base(estilo)
        {
            if (!EstaCancelada(viewModel))
            {
                Y_NFC = y;
                return;
            }

            // Em 18 pt (Helvetica negrito, cerca de 238 pt) a linha cabe na largura útil do cupom, de 15 a 265 pt.
            primitiveComposer.BeginLocalState();
            primitiveComposer.SetFillColor(new DeviceRGBColor(0.35, 0.35, 0.35));
            primitiveComposer.SetFont(estilo.FonteCampoConteudoNegrito.FonteInterna, TamanhoFonte);
            primitiveComposer.ShowText("DOCUMENTO CANCELADO", new PointF(140, y + Altura / 2), XAlignmentEnum.Center, YAlignmentEnum.Middle, 0);
            primitiveComposer.End();

            Y_NFC = y + Altura;

            primitiveComposer.BeginLocalState();
            primitiveComposer.DrawLine(new PointF(15, Y_NFC), new PointF(265, Y_NFC));
            primitiveComposer.SetLineDash(new org.pdfclown.documents.contents.LineDash(new double[] { 3, 2 }));
            primitiveComposer.Stroke();
            primitiveComposer.End();
        }

        internal static bool EstaCancelada(DanfeViewModel viewModel) =>
            viewModel.IsCancelled || viewModel.CodigoStatusReposta == StatusCancelada;
    }
}
