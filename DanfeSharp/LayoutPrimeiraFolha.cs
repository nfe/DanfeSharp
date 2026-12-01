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
    /// altura da primeira folha. Quando cabem, nada muda. Quando não cabem, os passos, em ordem:</para>
    /// <list type="number">
    /// <item>quadro de duplicatas no leiaute compacto (6 por linha no retrato, 7 na paisagem),
    /// só se ele ficar mais baixo que o padrão;</item>
    /// <item>últimas linhas de duplicatas para quadros de continuação nas folhas seguintes;</item>
    /// <item>idem para as formas de pagamento.</item>
    /// </list>
    /// <para>Quando linhas mudam de folha, o encaixe libera também a altura mínima da tabela de
    /// produtos (cabeçalhos e uma linha), para os produtos começarem na primeira folha.</para>
    /// <para>Nunca lança exceção: o DANFE da emissão não pode deixar de ser gerado. Se os quadros
    /// fixos não cabem nem sem duplicatas e pagamentos (por exemplo, local de entrega e de
    /// retirada em paisagem com o leiaute da Reforma Tributária), a primeira folha sai com eles
    /// sobrepostos, como antes desta correção: nfe/DanfeSharp#63.</para>
    /// </remarks>
    internal static class LayoutPrimeiraFolha
    {
        /// <summary>
        /// Ajusta os quadros da primeira folha e devolve os quadros de continuação, em ordem.
        /// </summary>
        /// <param name="danfe">DANFE ainda não gerado.</param>
        /// <param name="alturaMinimaTabelaComLinha">Altura da tabela de produtos com cabeçalhos e uma linha.</param>
        /// <param name="encaixou">Verdadeiro quando os quadros não cabiam e o encaixe agiu.</param>
        public static List<BlocoContinuacao> Ajustar(Danfe danfe, float alturaMinimaTabelaComLinha, out bool encaixou)
        {
            var continuacoes = new List<BlocoContinuacao>();
            encaixou = DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe) < 0;
            if (!encaixou) return continuacoes;

            int indiceDuplicatas = danfe._Blocos.FindIndex(b => b is BlocoDuplicataFatura);
            if (indiceDuplicatas >= 0)
            {
                var padrao = danfe._Blocos[indiceDuplicatas];
                var compacto = new BlocoDuplicataFatura(danfe.ViewModel, danfe.EstiloPadrao, compacto: true) { Width = padrao.Width };

                // Com poucas duplicatas, o compacto (3 linhas de texto) é mais alto que o padrão (2).
                if (compacto.Height < padrao.Height) danfe._Blocos[indiceDuplicatas] = compacto;
                if (DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe) >= 0) return continuacoes;
            }

            MoverParaContinuacao<BlocoDuplicataFatura>(danfe, alturaMinimaTabelaComLinha, continuacoes);
            MoverParaContinuacao<BlocoFormaPagamento>(danfe, alturaMinimaTabelaComLinha, continuacoes);
            return continuacoes;
        }

        private static void MoverParaContinuacao<T>(Danfe danfe, float alvo, List<BlocoContinuacao> continuacoes) where T : BlocoBase
        {
            int indice = danfe._Blocos.FindIndex(b => b is T);
            if (indice < 0) return;

            float faltante = alvo - DanfePagina.CalcularAlturaCorpoPrimeiraPagina(danfe);
            if (faltante <= 0) return;

            var continuacao = BlocoContinuacao.TirarDoFim(danfe._Blocos[indice], faltante, out bool origemVazia);
            if (continuacao == null) return;

            if (origemVazia) danfe._Blocos.RemoveAt(indice);
            continuacoes.Add(continuacao);
        }
    }
}
