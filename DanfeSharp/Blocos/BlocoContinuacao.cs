using System.Collections.Generic;
using DanfeSharp.Modelo;

namespace DanfeSharp.Blocos
{
    /// <summary>
    /// Quadro de continuação (nfe/DanfeSharp#60): recebe as linhas de um quadro da primeira
    /// folha que não couberam nela (duplicatas ou formas de pagamento) e é desenhado no topo
    /// das folhas seguintes, antes da tabela de produtos. A posição [0] da pilha é sempre o
    /// cabeçalho; as linhas vêm depois.
    /// </summary>
    internal class BlocoContinuacao : BlocoBase
    {
        public const string SufixoContinuacao = " (continuação)";

        private BlocoContinuacao(DanfeViewModel viewModel, Estilo estilo, string titulo, IEnumerable<DrawableBase> linhas)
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

        /// <summary>Quantidade de linhas, sem o cabeçalho.</summary>
        public int QuantidadeLinhas => MainVerticalStack.Drawables.Count - 1;

        public override PosicaoBloco Posicao => PosicaoBloco.Topo;

        /// <summary>
        /// Tira do fim do quadro <paramref name="origem"/> as linhas necessárias para liberar
        /// <paramref name="alturaFaltante"/> (ou todas, se não bastarem) e devolve um quadro de
        /// continuação com elas. Sem nenhuma linha movida, devolve <c>null</c>.
        /// </summary>
        /// <param name="origem">Quadro da primeira folha; a posição [0] da pilha é o cabeçalho.</param>
        /// <param name="alturaFaltante">Altura a liberar na primeira folha.</param>
        /// <param name="origemVazia">Verdadeiro quando todas as linhas saíram: o quadro deve sair da primeira folha.</param>
        public static BlocoContinuacao TirarDoFim(BlocoBase origem, float alturaFaltante, out bool origemVazia)
        {
            var linhas = origem.MainVerticalStack.Drawables;
            var movidas = new List<DrawableBase>();
            float liberada = 0;

            while (linhas.Count > 1 && liberada < alturaFaltante)
            {
                var linha = linhas[linhas.Count - 1];
                linhas.RemoveAt(linhas.Count - 1);
                movidas.Insert(0, linha);
                liberada += linha.Height;
            }

            origemVazia = linhas.Count == 1;
            if (movidas.Count == 0) return null;

            string titulo = origemVazia ? origem.Cabecalho : origem.Cabecalho + SufixoContinuacao;
            return new BlocoContinuacao(origem.ViewModel, origem.Estilo, titulo, movidas);
        }

        /// <summary>
        /// Separa as linhas iniciais que cabem em <paramref name="altura"/> (com o cabeçalho) num
        /// quadro novo, que é devolvido. As demais ficam neste quadro, com o título de continuação,
        /// para a folha seguinte. Sem nenhuma linha que caiba, devolve <c>null</c>, a menos que
        /// <paramref name="aoMenosUmaLinha"/> obrigue a levar a primeira (garante que cada folha
        /// avança).
        /// </summary>
        public BlocoContinuacao Dividir(float altura, bool aoMenosUmaLinha)
        {
            var linhas = MainVerticalStack.Drawables;
            float disponivel = altura - linhas[0].Height;
            int quantidade = 0;
            float ocupada = 0;

            while (quantidade < QuantidadeLinhas && ocupada + linhas[quantidade + 1].Height <= disponivel)
            {
                ocupada += linhas[quantidade + 1].Height;
                quantidade++;
            }

            if (quantidade == 0 && aoMenosUmaLinha && QuantidadeLinhas > 0) quantidade = 1;
            if (quantidade == 0) return null;

            var parte = new BlocoContinuacao(ViewModel, Estilo, Titulo, linhas.GetRange(1, quantidade));
            linhas.RemoveRange(1, quantidade);

            if (!Titulo.EndsWith(SufixoContinuacao)) Titulo += SufixoContinuacao;
            linhas[0] = new CabecalhoBloco(Estilo, Titulo);

            return parte;
        }
    }
}
