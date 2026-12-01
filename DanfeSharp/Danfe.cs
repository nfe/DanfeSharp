using System;
using System.Collections.Generic;
using System.Linq;
using DanfeSharp.Blocos;
using org.pdfclown.documents;
using org.pdfclown.documents.contents.fonts;
using org.pdfclown.files;
using DanfeSharp.Modelo;

namespace DanfeSharp
{
    public class Danfe : IDisposable
    {
        public DanfeViewModel ViewModel { get; private set; }
        public File File { get; private set; }
        internal Document PdfDocument { get; private set; }

        internal BlocoCanhoto Canhoto { get; private set; }
        internal BlocoIdentificacaoEmitente IdentificacaoEmitente { get; private set; }
        internal BlocoDadosAdicionais DadosAdicionais { get; private set; }
        internal List<BlocoEventoBase> Blocos { get; private set; }

        internal List<BlocoBase> _Blocos;

        /// <summary>
        /// Quadros de continuação ainda não desenhados (nfe/DanfeSharp#60): linhas de duplicatas
        /// ou de formas de pagamento que não couberam na primeira folha.
        /// </summary>
        internal List<BlocoContinuacao> Continuacoes { get; private set; } = new List<BlocoContinuacao>();

        /// <summary>
        /// Verdadeiro quando os quadros da primeira folha não cabiam e o <see cref="LayoutPrimeiraFolha"/>
        /// os encaixou (nfe/DanfeSharp#60).
        /// </summary>
        internal bool PrimeiraFolhaEncaixada { get; private set; }
        internal Estilo EstiloPadrao { get; private set; }

        internal List<DanfePagina> Paginas { get; private set; }

        private readonly StandardType1Font _FonteRegular;
        private readonly StandardType1Font _FonteNegrito;
        private readonly StandardType1Font _FonteItalico;
        private readonly StandardType1Font.FamilyEnum _FonteFamilia;

        private Boolean _FoiGerado;
        private readonly string _creditos;
        private readonly string _metadataCriador;

        private org.pdfclown.documents.contents.xObjects.XObject _LogoObject = null;

        public Danfe(DanfeViewModel viewModel, string creditos = null, string metadataCriador = null)
        {
            _creditos = creditos ?? "Impresso com DanfeSharp";
            _metadataCriador = metadataCriador ?? String.Format("{0} {1} - {2}", "DanfeSharp", System.Reflection.Assembly.GetExecutingAssembly().GetName().Version, "https://github.com/SilverCard/DanfeSharp");

            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            _Blocos = new List<BlocoBase>();
            File = new File();
            PdfDocument = File.Document;

            // De acordo com o item 7.7, a fonte deve ser Times New Roman ou Courier New.
            _FonteFamilia = StandardType1Font.FamilyEnum.Times;
            _FonteRegular = new StandardType1Font(PdfDocument, _FonteFamilia, false, false);
            _FonteNegrito = new StandardType1Font(PdfDocument, _FonteFamilia, true, false);
            _FonteItalico = new StandardType1Font(PdfDocument, _FonteFamilia, false, true);

            EstiloPadrao = CriarEstilo();

            Paginas = new List<DanfePagina>();
            Canhoto = CriarBloco<BlocoCanhoto>();
            IdentificacaoEmitente = AdicionarBloco<BlocoIdentificacaoEmitente>();  
            AdicionarBloco<BlocoDestinatarioRemetente>();

            if (ViewModel.LocalRetirada != null && ViewModel.ExibirBlocoLocalRetirada)
                AdicionarBloco<BlocoLocalRetirada>();

            if (ViewModel.LocalEntrega != null && ViewModel.ExibirBlocoLocalEntrega)
                AdicionarBloco<BlocoLocalEntrega>();

            if (ViewModel.Duplicatas.Count > 0)
                AdicionarBloco<BlocoDuplicataFatura>();

            if (ViewModel.Pagamento != null && ViewModel.Pagamento.Any(p => p.DetalhePagamento != null && p.DetalhePagamento.Count > 0))
                AdicionarBloco<BlocoFormaPagamento>();

            var estiloTotais = ViewModel.Orientacao == Orientacao.Paisagem ? EstiloPadrao : CriarEstilo(4.75F);

            // NT 2026.010: no leiaute da Reforma Tributária, os totais seguem o modelo de referência ("Total dos
            // Produtos e Total da Nota", "Total do ICMS/IPI") e o "Total do IBS/CBS/IS" vem logo após o do ICMS/IPI
            // (item 4.1).
            if (ViewModel.UsarLeiauteReformaTributaria)
            {
                AdicionarBloco<BlocoTotaisNota>(estiloTotais);
                AdicionarBloco<BlocoTotalIcmsIpi>(estiloTotais);
                AdicionarBloco<BlocoCalculoIbsCbsIs>(estiloTotais);
            }
            else
            {
                AdicionarBloco<BlocoCalculoImposto>(estiloTotais);
            }

            AdicionarBloco<BlocoTransportador>();
            DadosAdicionais = AdicionarBloco<BlocoDadosAdicionais>(CriarEstilo(tFonteCampoConteudo: 8));

            if(ViewModel.CalculoIssqn.Mostrar)
                AdicionarBloco<BlocoCalculoIssqn>();

            AdicionarMetadata();

            _FoiGerado = false;
        }
        
        public void AdicionarLogoImagem(System.IO.Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            var img = org.pdfclown.documents.contents.entities.Image.Get(stream);
            if (img == null) throw new InvalidOperationException("O logotipo não pode ser carregado, certifique-se que a imagem esteja no formato JPEG não progressivo.");
            _LogoObject = img.ToXObject(PdfDocument);
        }

        public void AdicionarLogoPdf(System.IO.Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            using (var pdfFile = new org.pdfclown.files.File(new org.pdfclown.bytes.Stream(stream)))
            {
                _LogoObject = pdfFile.Document.Pages[0].ToXObject(PdfDocument);
            }
        }

        public void AdicionarLogoImagem(String path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentException(nameof(path));

            using(var fs = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read))
            {
                AdicionarLogoImagem(fs);
            }
        }

        public void AdicionarLogoPdf(String path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentException(nameof(path));

            using (var fs = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read))
            {
                AdicionarLogoPdf(fs);
            }
        }

        /// <summary>
        /// QR Code do leiaute da Reforma Tributária (NT 2026.010, itens 4.4 e 4.5): exibido só quando o XML traz o
        /// infNFeSupl/qrCode. O leiaute atual não imprime QR Code.
        /// </summary>
        private org.pdfclown.documents.contents.xObjects.XObject CriarQrCode()
        {
            if (!ViewModel.UsarLeiauteReformaTributaria || String.IsNullOrWhiteSpace(ViewModel.QrCode))
                return null;

            return GerarQrCode.GerarXObject(ViewModel.QrCode, PdfDocument);
        }

        private void AdicionarMetadata()
        {
            var info = PdfDocument.Information;
            info[new org.pdfclown.objects.PdfName("ChaveAcesso")] = ViewModel.ChaveAcesso;
            info[new org.pdfclown.objects.PdfName("TipoDocumento")] = "DANFE";
            info.CreationDate = DateTime.Now;
            info.Title = "DANFE (Documento auxiliar da NFe)";
            info.Creator = _metadataCriador;
        }

        private Estilo CriarEstilo(float tFonteCampoCabecalho = 6, float tFonteCampoConteudo = 10)
        {
            return new Estilo(_FonteRegular, _FonteNegrito, _FonteItalico, tFonteCampoCabecalho, tFonteCampoConteudo);
        }

        public void Gerar()
        {
            if (_FoiGerado) throw new InvalidOperationException("O Danfe já foi gerado.");

            IdentificacaoEmitente.Logo = _LogoObject;
            DadosAdicionais.QrCode = CriarQrCode();
            var tabela = new TabelaProdutosServicos(ViewModel, EstiloPadrao);
            PrimeiraFolhaEncaixada = DanfePagina.CalcularAlturaCorpoPrimeiraPagina(this) < 0;
            Continuacoes = LayoutPrimeiraFolha.Ajustar(this, tabela.AlturaMinimaComLinha);

            int paginasSemEspacoConsecutivas = 0;

            // O DANFE termina quando a tabela de produtos está completa e não há
            // quadro de continuação pendente (#60): com poucos produtos, a tabela
            // termina antes das continuações, e as folhas seguintes desenham só
            // elas. Cada folha a partir da segunda desenha ao menos uma linha de
            // continuação, então o laço sempre termina. A primeira folha é
            // sempre desenhada, com a tabela (vazia quando não há produtos).
            bool tabelaTerminada = false;

            do
            {
                DanfePagina p = CriarPagina();

                if (tabelaTerminada) continue;

                // Quando os quadros da folha não deixam altura nem para os
                // cabeçalhos da tabela de produtos, a tabela não tem onde
                // renderizar: pulamos para a próxima página. Com os cabeçalhos
                // mas sem nenhuma linha, a tabela sai vazia e os produtos
                // seguem na próxima folha, como antes do #60.
                // Na primeira folha, o LayoutPrimeiraFolha já encaixou os
                // quadros sem sobreposição (#60). Nas seguintes, só aparecem
                // BlocoIdentificacaoEmitente (único com
                // VisivelSomentePrimeiraPagina = false) e os quadros de
                // continuação. Folha cheia de continuação não conta como folha
                // sem espaço: cada folha desenha ao menos uma linha dela.
                if (p.RetanguloCorpo.Size.Height < tabela.AlturaMinima)
                {
                    if (Continuacoes.Count == 0) paginasSemEspacoConsecutivas++;
                    // Proteção contra loop infinito: se 2 páginas seguidas não
                    // têm espaço, algo está fundamentalmente errado com o
                    // layout — aborta com mensagem útil.
                    if (paginasSemEspacoConsecutivas > 1)
                    {
                        throw new InvalidOperationException(
                            "Não foi possível renderizar a tabela de produtos: " +
                            "os blocos do cabeçalho consomem toda a altura disponível em duas páginas consecutivas. " +
                            "Reduza blocos opcionais (LocalRetirada/LocalEntrega, infCpl longas) ou use orientação Retrato.");
                    }
                    continue;
                }

                paginasSemEspacoConsecutivas = 0;

                tabela.SetPosition(p.RetanguloCorpo.Location);
                tabela.SetSize(p.RetanguloCorpo.Size);
                tabela.Draw(p.Gfx);

                p.Gfx.Stroke();
                p.Gfx.Flush();

                tabelaTerminada = tabela.CompletamenteDesenhada;
            }
            while (!tabelaTerminada || Continuacoes.Count > 0);

            PreencherNumeroFolhas();
            _FoiGerado = true;
        }

        private DanfePagina CriarPagina()
        {
            DanfePagina p = new DanfePagina(this);

            Paginas.Add(p);
            
            p.DesenharBlocos(Paginas.Count == 1);

            if (string.IsNullOrWhiteSpace(_creditos) == false)
            {
                p.DesenharCreditos(_creditos);
            } 

            // Ambiente de homologação
            // 7. O DANFE emitido para representar NF-e cujo uso foi autorizado em ambiente de
            // homologação sempre deverá conter a frase “SEM VALOR FISCAL” no quadro “Informações
            // Complementares” ou em marca d’água destacada.
            if (ViewModel.TipoAmbiente == 2)
            {
                p.DesenharAvisoHomologacao();
            }

            // NF-e cancelada — marca d'água "DOCUMENTO CANCELADO".
            // Detecção primária via ViewModel.IsCancelled (flag explícita do
            // consumer, refletindo cancelamento via evento NFeProcEvento
            // tpEvento=110111). Fallback via cStat==101 cobre cenário raro de
            // XML modificado para refletir cancelamento (compatibilidade com
            // abordagem da PR #8 de 2023). Ver spec danfe-cancelled-watermark.
            if (ViewModel.IsCancelled || ViewModel.CodigoStatusReposta == 101)
            {
                p.DesenharAvisoCancelamento();
            }

            return p;
        }

        internal T CriarBloco<T>() where T : BlocoBase
        {
            return (T)Activator.CreateInstance(typeof(T), ViewModel, EstiloPadrao);
        }

        internal T CriarBloco<T>(Estilo estilo) where T : BlocoBase
        {
            return (T)Activator.CreateInstance(typeof(T), ViewModel, estilo);
        }

        internal T AdicionarBloco<T>() where T: BlocoBase
        {
            var bloco = CriarBloco<T>();
            _Blocos.Add(bloco);
            return bloco;
        }

        internal T AdicionarBloco<T>(Estilo estilo) where T : BlocoBase
        {
            var bloco = CriarBloco<T>(estilo);
            _Blocos.Add(bloco);
            return bloco;
        }

        internal void AdicionarBloco(BlocoBase bloco)
        {
            _Blocos.Add(bloco);
        }

        internal void PreencherNumeroFolhas()
        {
            int nFolhas = Paginas.Count;
            for (int i = 0; i < Paginas.Count; i++)
            {
                Paginas[i].DesenhaNumeroPaginas(i + 1, nFolhas);               
            }
        }

        public void Salvar(String path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentException(nameof(path));

            File.Save(path, SerializationModeEnum.Incremental);
        }

        public void Salvar(System.IO.Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            File.Save(new org.pdfclown.bytes.Stream(stream), SerializationModeEnum.Incremental);            
        }

        #region IDisposable Support
        private bool disposedValue = false; // To detect redundant calls

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    File.Dispose();
                }

                // TODO: free unmanaged resources (unmanaged objects) and override a finalizer below.
                // TODO: set large fields to null.

                disposedValue = true;
            }
        }

        // TODO: override a finalizer only if Dispose(bool disposing) above has code to free unmanaged resources.
        // ~Danfe() {
        //   // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
        //   Dispose(false);
        // }

        // This code added to correctly implement the disposable pattern.
        public void Dispose()
        {
            // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
            Dispose(true);
            // TODO: uncomment the following line if the finalizer is overridden above.
            // GC.SuppressFinalize(this);
        }
        #endregion
    }
}
