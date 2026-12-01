using System.Collections.Generic;
using DanfeSharp.Blocos;

namespace DanfeSharp
{
    /// <summary>
    /// Encaixa os quadros da primeira folha do DANFE sem sobreposição (nfe/DanfeSharp#60).
    /// </summary>
    /// <remarks>
    /// <para>Os quadros do topo (emitente, destinatário, duplicatas, formas de pagamento etc.)
    /// e os presos ao rodapé (cálculo do imposto, transportador, dados adicionais) dividem a
    /// altura da primeira folha. Quando não cabem, os do topo invadem os do rodapé. Os passos,
    /// em ordem, até caber:</para>
    /// <list type="number">
    /// <item>quadro de duplicatas no leiaute compacto (6 por linha no retrato, 7 na paisagem);</item>
    /// <item>últimas linhas de duplicatas para a folha seguinte, num quadro de continuação;</item>
    /// <item>últimas linhas de formas de pagamento para a folha seguinte, idem.</item>
    /// </list>
    /// <para>Nunca lança exceção: o DANFE da emissão não pode deixar de ser gerado. Se nada disso
    /// bastar (nenhum caso real conhecido), os quadros ficam como antes desta correção.</para>
    /// </remarks>
    internal static class LayoutPrimeiraFolha
    {
        public const string SufixoContinuacao = " (continuação)";

        /// <summary>
        /// Ajusta os quadros da primeira folha e devolve os quadros de continuação, em ordem.
        /// </summary>
        public static List<BlocoContinuacao> Ajustar(Danfe danfe)
        {
            var continuacoes = new List<BlocoContinuacao>();
            if (Cabe(danfe)) return continuacoes;

            int indiceDuplicatas = danfe._Blocos.FindIndex(b => b is BlocoDuplicataFatura);
            if (indiceDuplicatas >= 0)
            {
                danfe._Blocos[indiceDuplicatas] = new BlocoDuplicataFatura(danfe.ViewModel, danfe.EstiloPadrao, compacto: true);
                if (Cabe(danfe)) return continuacoes;
            }

            MoverLinhasExcedentes<BlocoDuplicataFatura>(danfe, continuacoes);
            if (Cabe(danfe)) return continuacoes;

            MoverLinhasExcedentes<BlocoFormaPagamento>(danfe, continuacoes);
            return continuacoes;
        }

        private static bool Cabe(Danfe danfe) => DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe) >= 0;

        /// <summary>
        /// Tira linhas do fim do quadro até a primeira folha caber (ou o quadro ficar sem linhas)
        /// e as põe num quadro de continuação. Sem nenhuma linha, o quadro sai da primeira folha.
        /// </summary>
        private static void MoverLinhasExcedentes<T>(Danfe danfe, List<BlocoContinuacao> continuacoes) where T : BlocoBase
        {
            int indice = danfe._Blocos.FindIndex(b => b is T);
            if (indice < 0) return;

            var bloco = danfe._Blocos[indice];
            var linhas = bloco.MainVerticalStack.Drawables; // [0] é o cabeçalho do quadro
            var movidas = new List<DrawableBase>();

            while (linhas.Count > 1 && !Cabe(danfe))
            {
                movidas.Insert(0, linhas[linhas.Count - 1]);
                linhas.RemoveAt(linhas.Count - 1);
            }

            if (movidas.Count == 0) return;

            string titulo = bloco.Cabecalho;
            if (linhas.Count == 1)
                danfe._Blocos.RemoveAt(indice);
            else
                titulo += SufixoContinuacao;

            continuacoes.Add(new BlocoContinuacao(danfe.ViewModel, danfe.EstiloPadrao, titulo, movidas));
        }
    }
}
