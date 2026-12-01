using System.Collections.Generic;
using DanfeSharp.Modelo;

namespace DanfeSharp.Blocos
{
    /// <summary>
    /// Quadro de continuação (nfe/DanfeSharp#60): recebe as linhas de um quadro da primeira
    /// folha que não couberam nela (duplicatas ou formas de pagamento) e é desenhado no topo
    /// das folhas seguintes, antes da tabela de produtos.
    /// </summary>
    internal class BlocoContinuacao : BlocoBase
    {
        public BlocoContinuacao(DanfeViewModel viewModel, Estilo estilo, string titulo, IEnumerable<DrawableBase> linhas)
            : base(viewModel, estilo)
        {
            Titulo = titulo;
            MainVerticalStack.Add(new CabecalhoBloco(estilo, titulo));

            foreach (var linha in linhas)
            {
                MainVerticalStack.Add(linha);
            }
        }

        public string Titulo { get; private set; }

        /// <summary>Título para a parte que segue em outra folha.</summary>
        public string TituloContinuacao =>
            Titulo.EndsWith(LayoutPrimeiraFolha.SufixoContinuacao) ? Titulo : Titulo + LayoutPrimeiraFolha.SufixoContinuacao;

        public override PosicaoBloco Posicao => PosicaoBloco.Topo;
    }
}
