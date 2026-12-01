using System.Linq;
using DanfeSharp.Modelo;

namespace DanfeSharp.Blocos 
{
    internal class BlocoDuplicataFatura : BlocoBase 
    {
        public BlocoDuplicataFatura(DanfeSharp.Modelo.DanfeViewModel viewModel, Estilo estilo)
            : this(viewModel, estilo, compacto: false)
        {
        }

        /// <param name="viewModel">Dados do DANFE.</param>
        /// <param name="estilo">Estilo dos campos.</param>
        /// <param name="compacto">
        /// Leiaute compacto (nfe/DanfeSharp#60): 6 duplicatas por linha no retrato e 7 na
        /// paisagem, com os campos empilhados. O <see cref="LayoutPrimeiraFolha"/> o escolhe
        /// quando os quadros da primeira folha não cabem no leiaute padrão.
        /// </param>
        public BlocoDuplicataFatura(DanfeSharp.Modelo.DanfeViewModel viewModel, Estilo estilo, bool compacto)
            : base(viewModel, estilo)
        {
            Compacto = compacto;
            var de = viewModel.Duplicatas.Select(x => new Duplicata(estilo, x, compacto)).ToList();
            var eh = de.First().Height;

            // Padrão: 3 (retrato) e 4 (paisagem), para acomodar o layout
            // horizontal dos 3 campos (Número/Vencimento/Valor) dentro de cada
            // Duplicata — sem isso os valores ficariam cortados em colunas
            // estreitas. Ver Duplicata.cs:Draw. Compacto: 6 e 7, com os campos
            // empilhados.
            int numeroElementosLinha = compacto
                ? (ViewModel.IsPaisagem ? 7 : 6)
                : (ViewModel.IsPaisagem ? 4 : 3);
            int i = 0;

            while (i < de.Count) 
            {
                FlexibleLine fl = new FlexibleLine (Width, eh);

                int i2;
                for (i2 = 0; i2 < numeroElementosLinha && i < de.Count; i2++, i++) 
                {
                    fl.ComElemento (de[i]);
                }

                // Preenche o resto da linha com celulas vazias (apenas borda)
                // para que o quadro va ate a margem direita mesmo quando o
                // numero de duplicatas nao e multiplo de numeroElementosLinha
                // — antes ficava espaco em branco sem borda, truncando o
                // quadro visualmente.
                for (; i2 < numeroElementosLinha; i2++)
                    fl.ComElemento (new CelulaVazia (estilo));

                fl.ComLargurasIguais ();
                MainVerticalStack.Add (fl);
            }
        }

        public bool Compacto { get; private set; }
        public override string Cabecalho => "Fatura / Duplicata";
        public override PosicaoBloco Posicao => PosicaoBloco.Topo;
    }
}