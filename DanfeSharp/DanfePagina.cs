using System;
using System.Drawing;
using System.Linq;
using DanfeSharp.Blocos;
using DanfeSharp.Graphics;
using org.pdfclown.documents;
using org.pdfclown.documents.contents.composition;

namespace DanfeSharp
{
    internal class DanfePagina
    {
        public Danfe Danfe { get; private set; }
        public Page PdfPage { get; private set; }
        public PrimitiveComposer PrimitiveComposer { get; private set; }
        public Gfx Gfx { get; private set; }
        public RectangleF RetanguloNumeroFolhas { get;  set; }
        public RectangleF RetanguloCorpo { get; private set; }
        public RectangleF RetanguloDesenhavel { get; private set; }
        public RectangleF RetanguloCreditos { get; private set; }
        public RectangleF Retangulo { get; private set; }

        /// <summary>
        /// Área das marcas d'água "SEM VALOR FISCAL" e "DOCUMENTO CANCELADO" (nfe/DanfeSharp#60).
        /// Na folha que não passou pelo encaixe, é a área da tabela de produtos, como antes; só quando
        /// ela não tem altura (antes lançava exceção) a marca vai para a folha inteira. Na primeira
        /// folha encaixada e nas folhas com continuação, é a área abaixo dos quadros fixos, ou a folha
        /// inteira quando essa área é baixa demais para o texto.
        /// </summary>
        public RectangleF RetanguloAviso { get; private set; }

        /// <summary>Altura mínima da área da marca d'água (as duas linhas do aviso de homologação).</summary>
        private const float AlturaMinimaAviso = 30F;

        public DanfePagina(Danfe danfe)
        {
            Danfe = danfe ?? throw new ArgumentNullException(nameof(danfe));
            PdfPage = new Page(Danfe.PdfDocument);
            Danfe.PdfDocument.Pages.Add(PdfPage);

            Retangulo = CalcularRetangulo(Danfe.ViewModel.Orientacao);

            // IMPORTANTE: o tamanho da página precisa ser definido ANTES de instanciar o
            // PrimitiveComposer. O pdfclown captura a altura da página (usada no flip do eixo Y
            // para origem no topo-esquerdo) no momento da construção do composer. Se o composer
            // for criado com o tamanho default (A4 retrato, 297mm) e a página só for redimensionada
            // para paisagem (210mm) depois, todo o conteúdo fica deslocado ~87mm para cima e o
            // cabeçalho sai da página. Ver DanfeEventoPagina para o mesmo cuidado.
            PdfPage.Size = new SizeF(Retangulo.Width.ToPoint(), Retangulo.Height.ToPoint());

            PrimitiveComposer = new PrimitiveComposer(PdfPage);
            Gfx = new Gfx(PrimitiveComposer);

            RetanguloDesenhavel = Retangulo.InflatedRetangle(Danfe.ViewModel.Margem);
            RetanguloCreditos = new RectangleF(RetanguloDesenhavel.X, RetanguloDesenhavel.Bottom + Danfe.EstiloPadrao.PaddingSuperior, RetanguloDesenhavel.Width, Retangulo.Height - RetanguloDesenhavel.Height - Danfe.EstiloPadrao.PaddingSuperior);
        }

        private static RectangleF CalcularRetangulo(Orientacao orientacao)
        {
            return orientacao == Orientacao.Retrato
                ? new RectangleF(0, 0, Constantes.A4Largura, Constantes.A4Altura)
                : new RectangleF(0, 0, Constantes.A4Altura, Constantes.A4Largura);
        }

        /// <summary>
        /// Altura que sobra para a tabela de produtos na primeira folha, calculada sem desenhar
        /// nada, com a mesma conta de <see cref="DesenharCanhoto"/> e <see cref="DesenharBlocos"/>.
        /// Negativa quando os quadros da primeira folha não cabem: os quadros do topo invadem os do
        /// rodapé (nfe/DanfeSharp#60).
        /// </summary>
        internal static float CalcularAlturaCorpoPrimeiraPagina(Danfe danfe)
        {
            var desenhavel = CalcularRetangulo(danfe.ViewModel.Orientacao).InflatedRetangle(danfe.ViewModel.Margem);
            desenhavel = RetirarCanhotos(danfe, desenhavel);

            float altura = desenhavel.Height;

            foreach (var bloco in danfe._Blocos)
            {
                bloco.Width = desenhavel.Width;
                altura -= bloco.Height;
            }

            return altura;
        }

        /// <summary>
        /// Retângulo desenhável depois do espaço dos canhotos: no topo no retrato e à esquerda,
        /// girados, na paisagem. Também ajusta a largura do canhoto. Conta única de
        /// <see cref="DesenharCanhoto"/> e <see cref="CalcularAlturaCorpoPrimeiraPagina"/>.
        /// </summary>
        private static RectangleF RetirarCanhotos(Danfe danfe, RectangleF desenhavel)
        {
            int canhotos = danfe.ViewModel.QuantidadeCanhotos;
            if (canhotos == 0) return desenhavel;

            var canhoto = danfe.Canhoto;

            if (danfe.ViewModel.Orientacao == Orientacao.Retrato)
            {
                canhoto.Width = desenhavel.Width;
                return desenhavel.CutTop(canhoto.Height * canhotos);
            }

            canhoto.Width = desenhavel.Height;
            return desenhavel.CutLeft(canhoto.Height * canhotos);
        }

        /// <summary>
        /// Desenha, a partir da segunda folha, os quadros de continuação pendentes
        /// (nfe/DanfeSharp#60), logo abaixo dos quadros fixos. Um quadro que não cabe inteiro
        /// é dividido: as linhas que cabem saem nesta folha, e o resto segue para a próxima.
        /// </summary>
        private void DesenharContinuacoes()
        {
            var pendentes = Danfe.Continuacoes;
            bool desenhouNestaFolha = false;

            while (pendentes.Count > 0)
            {
                var bloco = pendentes[0];
                bloco.Width = RetanguloDesenhavel.Width;

                if (bloco.Height <= RetanguloDesenhavel.Height)
                {
                    DesenharNoTopo(bloco);
                    pendentes.RemoveAt(0);
                    desenhouNestaFolha = true;
                    continue;
                }

                // Numa folha sem continuação desenhada, ao menos uma linha sai: a geração sempre avança.
                var parte = bloco.Dividir(RetanguloDesenhavel.Height, aoMenosUmaLinha: !desenhouNestaFolha);
                if (parte != null)
                {
                    parte.Width = RetanguloDesenhavel.Width;
                    DesenharNoTopo(parte);
                }

                // Folha cheia: a tabela de produtos não divide a folha com uma continuação pendente.
                if (RetanguloDesenhavel.Height > 0)
                    RetanguloDesenhavel = RetanguloDesenhavel.CutTop(RetanguloDesenhavel.Height);
                return;
            }
        }

        private void DesenharNoTopo(BlocoBase bloco)
        {
            bloco.SetPosition(RetanguloDesenhavel.Location);
            RetanguloDesenhavel = RetanguloDesenhavel.CutTop(bloco.Height);
            bloco.Draw(Gfx);
        }

        public void DesenharCreditos(string creditos)
        {
            Gfx.DrawString(creditos, RetanguloCreditos, Danfe.EstiloPadrao.CriarFonteItalico(6), AlinhamentoHorizontal.Direita);
        }

        private void DesenharCanhoto()
        {
            if (Danfe.ViewModel.QuantidadeCanhotos == 0) return;

            var canhoto = Danfe.Canhoto;
            canhoto.SetPosition(RetanguloDesenhavel.Location);

            if (Danfe.ViewModel.Orientacao == Orientacao.Retrato)
            {           
                canhoto.Width = RetanguloDesenhavel.Width;

                for (int i = 0; i < Danfe.ViewModel.QuantidadeCanhotos; i++)
                {
                    canhoto.Draw(Gfx);
                    canhoto.Y += canhoto.Height;
                }

                RetanguloDesenhavel = RetirarCanhotos(Danfe, RetanguloDesenhavel);
            }
            else
            {
                canhoto.Width = RetanguloDesenhavel.Height;
                Gfx.PrimitiveComposer.BeginLocalState();
                Gfx.PrimitiveComposer.Rotate(90, new PointF(0, canhoto.Width + canhoto.X + canhoto.Y).ToPointMeasure());

                for (int i = 0; i < Danfe.ViewModel.QuantidadeCanhotos; i++)
                {
                    canhoto.Draw(Gfx);
                    canhoto.Y += canhoto.Height;
                }              

                Gfx.PrimitiveComposer.End();
                RetanguloDesenhavel = RetirarCanhotos(Danfe, RetanguloDesenhavel);

            }
        }

        public void DesenhaNumeroPaginas(int n, int total)
        {
            if (n <= 0) throw new ArgumentOutOfRangeException(nameof(n));
            if (total <= 0) throw new ArgumentOutOfRangeException(nameof(n));
            if (n > total) throw new ArgumentOutOfRangeException("O número da página atual deve ser menor que o total.");

            Gfx.DrawString($"Folha {n}/{total}", RetanguloNumeroFolhas, Danfe.EstiloPadrao.FonteNumeroFolhas, AlinhamentoHorizontal.Centro);
            Gfx.Flush();
        }

        public void DesenharAvisoHomologacao()
        {
            TextStack ts = new TextStack(RetanguloAviso) { AlinhamentoVertical = AlinhamentoVertical.Centro, AlinhamentoHorizontal = AlinhamentoHorizontal.Centro, LineHeightScale = 0.9F }
                        .AddLine("SEM VALOR FISCAL", Danfe.EstiloPadrao.CriarFonteRegular(48))
                        .AddLine("AMBIENTE DE HOMOLOGAÇÃO", Danfe.EstiloPadrao.CriarFonteRegular(30));

            Gfx.PrimitiveComposer.BeginLocalState();
            Gfx.PrimitiveComposer.SetFillColor(new org.pdfclown.documents.contents.colorSpaces.DeviceRGBColor(0.35, 0.35, 0.35));
            ts.Draw(Gfx);
            Gfx.PrimitiveComposer.End();
        }

        /// <summary>
        /// Desenha marca d'água "DOCUMENTO CANCELADO" centralizada no corpo da
        /// página. Padrão visual herdado de <see cref="DesenharAvisoHomologacao"/>
        /// — mesma fonte 48pt, mesma cor cinza médio RGB(0.35, 0.35, 0.35).
        /// Referência original: PR #8 do @mateuszanini (2023, branch
        /// feature/aviso-cancelamento), commit f658489. Disparo agora vem da
        /// flag <see cref="DanfeSharp.Modelo.DanfeViewModel.IsCancelled"/> em
        /// vez do cStat=101 do XML — reflete a realidade do cancelamento via
        /// evento separado em NF-e modelo 55.
        /// </summary>
        public void DesenharAvisoCancelamento()
        {
            TextStack ts = new TextStack(RetanguloAviso) { AlinhamentoVertical = AlinhamentoVertical.Centro, AlinhamentoHorizontal = AlinhamentoHorizontal.Centro, LineHeightScale = 0.9F }
                        .AddLine("DOCUMENTO CANCELADO", Danfe.EstiloPadrao.CriarFonteRegular(48));

            Gfx.PrimitiveComposer.BeginLocalState();
            Gfx.PrimitiveComposer.SetFillColor(new org.pdfclown.documents.contents.colorSpaces.DeviceRGBColor(0.35, 0.35, 0.35));
            ts.Draw(Gfx);
            Gfx.PrimitiveComposer.End();
        }

        public void DesenharBlocos(bool isPrimeirapagina = false)
        {
            if (isPrimeirapagina && Danfe.ViewModel.QuantidadeCanhotos > 0) DesenharCanhoto();

            var blocos = isPrimeirapagina ? Danfe._Blocos : Danfe._Blocos.Where(x => x.VisivelSomentePrimeiraPagina == false);

            foreach (var bloco in blocos)
            {
                bloco.Width = RetanguloDesenhavel.Width;

                if (bloco.Posicao == PosicaoBloco.Topo)
                {
                    bloco.SetPosition(RetanguloDesenhavel.Location);
                    RetanguloDesenhavel = RetanguloDesenhavel.CutTop(bloco.Height);
                }
                else
                {
                    bloco.SetPosition(RetanguloDesenhavel.X, RetanguloDesenhavel.Bottom - bloco.Height);
                    RetanguloDesenhavel = RetanguloDesenhavel.CutBottom(bloco.Height);
                }

                bloco.Draw(Gfx);

                if (bloco is BlocoIdentificacaoEmitente)
                {
                    var rf = (bloco as BlocoIdentificacaoEmitente).RetanguloNumeroFolhas;
                    RetanguloNumeroFolhas = rf;
                }
            }

            var abaixoDosQuadros = RetanguloDesenhavel;
            bool comContinuacao = !isPrimeirapagina && Danfe.Continuacoes.Count > 0;
            if (!isPrimeirapagina) DesenharContinuacoes();

            RetanguloCorpo = RetanguloDesenhavel;

            var folhaInteira = Retangulo.InflatedRetangle(Danfe.ViewModel.Margem);
            bool encaixada = comContinuacao || (isPrimeirapagina && Danfe.PrimeiraFolhaEncaixada);
            if (encaixada)
                RetanguloAviso = abaixoDosQuadros.Height >= AlturaMinimaAviso ? abaixoDosQuadros : folhaInteira;
            else
                RetanguloAviso = RetanguloCorpo.Height > 0 ? RetanguloCorpo : folhaInteira;
            Gfx.Flush();
        }
    }
}
