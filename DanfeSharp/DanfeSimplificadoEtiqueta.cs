using DanfeSharp.Elementos;
using DanfeSharp.Esquemas.NFe;
using DanfeSharp.Graphics;
using DanfeSharp.Modelo;
using org.pdfclown.documents;
using org.pdfclown.documents.contents.colorSpaces;
using org.pdfclown.documents.contents.composition;
using org.pdfclown.documents.contents.fonts;
using org.pdfclown.files;
using System;
using System.Collections.Generic;
using System.Drawing;

namespace DanfeSharp
{
    /// <summary>
    /// <para>DANFE Simplificado – Etiqueta (NF-e modelo 55 com tpImp=3), conforme a NT 2020.004 v1.10 e a
    /// cláusula nona, §§ 5º-A e 15-A, do Ajuste SINIEF 07/05: venda a varejo ao consumidor final em comércio
    /// eletrônico, telemarketing e processos semelhantes, com o documento fixado na embalagem.</para>
    /// <para>Uma página de 100 × 150 mm (etiqueta de transporte; a NT exige largura mínima de 55 mm). Campos
    /// obrigatórios da NT: título, emitente (nome, UF, CNPJ, IE), tipo de operação, série, número, data de
    /// emissão, destinatário/remetente (nome, UF, CNPJ/CPF, IE quando existir), chave de acesso com código de
    /// barras e protocolo de autorização de uso. O valor total, opcional desde a v1.10, é impresso. Fonte de 6 pt
    /// ou mais e títulos dos campos em negrito e maiúsculas. A chave de acesso e o código de barras ficam no topo,
    /// logo abaixo do título, na largura útil da etiqueta: a NT os pede no canto superior direito do papel.</para>
    /// </summary>
    public sealed class DanfeSimplificadoEtiqueta : IDisposable
    {
        /// <summary>Largura da etiqueta, em milímetros.</summary>
        public const float LarguraMm = 100;

        /// <summary>Altura da etiqueta, em milímetros.</summary>
        public const float AlturaMm = 150;

        /// <summary>Título obrigatório (NT 2020.004, item "Descrição").</summary>
        public const string Titulo = "DANFE SIMPLIFICADO – ETIQUETA";

        /// <summary>Tamanho mínimo de fonte exigido pela NT, em pontos.</summary>
        public const float TamanhoMinimoFonte = 6;

        private const float Margem = 4;
        private const float AlturaTitulo = 8;
        private const float AlturaCodigoBarras = 15;
        private const float LarguraCodigoBarras = 80;
        private const float AlturaCampo = 8;
        private const int StatusCancelada = 101;
        private const string TituloProtocoloAutorizacao = "PROTOCOLO DE AUTORIZAÇÃO DE USO";
        private const string TituloProtocoloEpec = "PROTOCOLO DO EVENTO EPEC";

        private readonly string _creditos;
        private readonly string _metadataCriador;
        private bool _foiGerado;
        private bool _descartado;

        public DanfeViewModel ViewModel { get; private set; }
        public File File { get; private set; }
        internal Document PdfDocument { get; private set; }
        internal Estilo EstiloPadrao { get; private set; }

        public DanfeSimplificadoEtiqueta(DanfeViewModel viewModel, string creditos = null, string metadataCriador = null)
        {
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            if (string.IsNullOrWhiteSpace(viewModel.ChaveAcesso))
                throw new ArgumentException("A chave de acesso é obrigatória no DANFE Simplificado – Etiqueta.", nameof(viewModel));

            _creditos = creditos ?? "Impresso com DanfeSharp";
            _metadataCriador = metadataCriador ?? string.Format("{0} {1} - {2}", "DanfeSharp", System.Reflection.Assembly.GetExecutingAssembly().GetName().Version, "https://github.com/SilverCard/DanfeSharp");

            File = FabricaPdf.CriarArquivo();
            PdfDocument = File.Document;

            var familia = StandardType1Font.FamilyEnum.Helvetica;
            var negrito = new StandardType1Font(PdfDocument, familia, true, false);
            var italico = new StandardType1Font(PdfDocument, familia, false, true);

            // A NT exige os títulos dos campos em negrito: o Estilo desenha o título do Campo com a fonte
            // "regular", então ela recebe a negrito. O conteúdo do Campo já sai em negrito (IsConteudoNegrito).
            EstiloPadrao = new Estilo(negrito, negrito, italico, 7, 10)
            {
                FonteTamanhoMinimo = TamanhoMinimoFonte
            };

            AdicionarMetadata();
        }

        public void Gerar()
        {
            if (_foiGerado) throw new InvalidOperationException("O Danfe já foi gerado.");

            var retangulo = new RectangleF(0, 0, LarguraMm, AlturaMm);
            var page = new Page(PdfDocument);
            PdfDocument.Pages.Add(page);

            // O tamanho da página precisa ser definido ANTES do PrimitiveComposer (ver DanfeEventoPagina).
            page.Size = new SizeF(retangulo.Width.ToPoint(), retangulo.Height.ToPoint());

            var composer = new PrimitiveComposer(page);
            var gfx = new Gfx(composer);

            var area = retangulo.InflatedRetangle(Margem);
            var y = area.Y;

            var titulo = new TextStack(new RectangleF(area.X, y, area.Width, AlturaTitulo))
            {
                AlinhamentoHorizontal = AlinhamentoHorizontal.Centro,
                AlinhamentoVertical = AlinhamentoVertical.Centro
            }.AddLine(Titulo, EstiloPadrao.CriarFonteNegrito(11));
            titulo.Draw(gfx);
            y += AlturaTitulo;

            // Chave de acesso e código de barras no topo (NT 2020.004: canto superior direito do papel).
            var codigoBarras = new Barcode128C(ViewModel.ChaveAcesso, EstiloPadrao, LarguraCodigoBarras)
            {
                Width = area.Width,
                Height = AlturaCodigoBarras
            };
            codigoBarras.SetPosition(area.X, y);
            codigoBarras.Draw(gfx);
            y += AlturaCodigoBarras;

            var chave = new Campo("CHAVE DE ACESSO", Formatador.FormatarChaveAcesso(ViewModel.ChaveAcesso), EstiloPadrao, AlinhamentoHorizontal.Centro)
            {
                Width = area.Width,
                Height = AlturaCampo
            };
            chave.SetPosition(area.X, y);
            chave.Draw(gfx);
            y += AlturaCampo;

            var campos = MontarCampos(area.Width);
            campos.SetPosition(area.X, y);
            campos.Draw(gfx);
            y += campos.Height + 1;

            gfx.DrawString(_creditos, new RectangleF(area.X, y, area.Width, 4), EstiloPadrao.CriarFonteItalico(TamanhoMinimoFonte), AlinhamentoHorizontal.Direita);

            // As marcas d'água ficam na área livre abaixo dos campos, para não cobrir nenhum dado.
            var areaLivreTopo = y + 5;
            var areaLivre = new RectangleF(area.X, areaLivreTopo, area.Width, area.Bottom - areaLivreTopo);

            var marcas = new List<string[]>();
            if (ViewModel.TipoAmbiente == 2) marcas.Add(new[] { "SEM VALOR FISCAL", "AMBIENTE DE HOMOLOGAÇÃO" });
            // Mesmo critério do DANFE retrato (spec danfe-cancelled-watermark): flag explícita ou cStat 101 no XML.
            if (ViewModel.IsCancelled || ViewModel.CodigoStatusReposta == StatusCancelada) marcas.Add(new[] { "DOCUMENTO", "CANCELADO" });

            for (int i = 0; i < marcas.Count; i++)
            {
                var altura = areaLivre.Height / marcas.Count;
                var faixa = new RectangleF(areaLivre.X, areaLivre.Y + i * altura, areaLivre.Width, altura);
                DesenharMarcaDagua(gfx, faixa, marcas[i][0], marcas[i][1]);
            }

            gfx.Stroke();
            gfx.Flush();

            _foiGerado = true;
        }

        private VerticalStack MontarCampos(float largura)
        {
            var emitente = ViewModel.Emitente ?? new EmpresaViewModel();
            var destinatario = ViewModel.Destinatario ?? new EmpresaViewModel();

            var campos = new VerticalStack(largura);

            // O retrato troca "DANFE" por "NOTA DE CRÉDITO"/"NOTA DE DÉBITO" (NumeroNfSerie2); aqui o tipo da nota vem num campo.
            var finalidade = Finalidade(ViewModel.Finalidade);
            if (finalidade != null)
            {
                campos.Add(new Campo("FINALIDADE", finalidade, EstiloPadrao) { Height = AlturaCampo });
            }

            campos.Add(new Campo("EMITENTE", emitente.RazaoSocial, EstiloPadrao) { Height = AlturaCampo });
            campos.Add(new LinhaCampos(EstiloPadrao, largura, AlturaCampo)
                .ComCampo("CNPJ / CPF", Formatador.FormatarCpfCnpj(emitente.CnpjCpf))
                .ComCampo("INSCRIÇÃO ESTADUAL", emitente.Ie)
                .ComCampo("UF", emitente.EnderecoUf)
                .ComLarguras(40, 40, 20));

            campos.Add(new LinhaCampos(EstiloPadrao, largura, AlturaCampo)
                .ComCampo("TIPO DE OPERAÇÃO", TipoOperacao(ViewModel.TipoNF))
                .ComCampo("SÉRIE", ViewModel.NfSerie.ToString())
                .ComCampo("NÚMERO", ViewModel.NfNumero.ToString(Formatador.FormatoNumeroNF))
                .ComCampo("DATA DE EMISSÃO", ViewModel.DataHoraEmissao.Formatar())
                .ComLarguras(32, 12, 26, 30));

            // Na operação de entrada (tpNF 0) a contraparte é o remetente, como no DANFE retrato.
            campos.Add(new Campo("DESTINATÁRIO / REMETENTE", destinatario.RazaoSocial, EstiloPadrao) { Height = AlturaCampo });
            campos.Add(new LinhaCampos(EstiloPadrao, largura, AlturaCampo)
                .ComCampo("CNPJ / CPF", Formatador.FormatarCpfCnpj(destinatario.CnpjCpf))
                .ComCampo("INSCRIÇÃO ESTADUAL", destinatario.Ie)
                .ComCampo("UF", destinatario.EnderecoUf)
                .ComLarguras(40, 40, 20));

            var valorTotal = ViewModel.CalculoImposto?.ValorTotalNota;
            campos.Add(new LinhaCampos(EstiloPadrao, largura, AlturaCampo)
                .ComCampo("VALOR TOTAL DA NF-E", valorTotal.HasValue ? $"R$ {valorTotal.Value.Formatar()}" : null)
                .ComCampo(TituloProtocolo(ViewModel), ViewModel.ProtocoloAutorizacao)
                .ComLarguras(40, 60));

            // Várias linhas: a justificativa (xJust) aceita até 256 caracteres e não pode sair cortada.
            var contingencia = ViewModel.TextoReservadoFisco();
            if (!string.IsNullOrWhiteSpace(contingencia))
            {
                campos.Add(new CampoMultilinha("DADOS DA CONTINGÊNCIA", contingencia.Replace("\r", " ").Replace("\n", " ").Trim(), EstiloPadrao));
            }

            return campos;
        }

        /// <summary>
        /// Na EPEC ainda não autorizada, o protocolo do view model é o do evento EPEC (cStat 135 ou 136), não o de
        /// autorização de uso: a NT 2020.004 pede o protocolo do EPEC, e o título diz qual é.
        /// </summary>
        internal static string TituloProtocolo(DanfeViewModel viewModel) =>
            viewModel.TipoEmissao == FormaEmissao.ContingenciaDPEC && (viewModel.CodigoStatusReposta == 135 || viewModel.CodigoStatusReposta == 136)
                ? TituloProtocoloEpec
                : TituloProtocoloAutorizacao;

        /// <summary>tpNF (B11): 0 = entrada, 1 = saída.</summary>
        internal static string TipoOperacao(int tipoNf) => tipoNf == 0 ? "0 - ENTRADA" : "1 - SAÍDA";

        // finNFe 5 e 6 (Nota de Crédito e Nota de Débito); as outras finalidades não ganham campo.
        internal static string Finalidade(int? finalidade) =>
            finalidade == 5 ? "NOTA DE CRÉDITO" : finalidade == 6 ? "NOTA DE DÉBITO" : null;

        private void DesenharMarcaDagua(Gfx gfx, RectangleF retangulo, string linha1, string linha2)
        {
            var ts = new TextStack(retangulo) { AlinhamentoVertical = AlinhamentoVertical.Centro, AlinhamentoHorizontal = AlinhamentoHorizontal.Centro, LineHeightScale = 0.9F }
                .AddLine(linha1, EstiloPadrao.CriarFonteNegrito(16))
                .AddLine(linha2, EstiloPadrao.CriarFonteNegrito(16));

            gfx.PrimitiveComposer.BeginLocalState();
            gfx.PrimitiveComposer.SetFillColor(new DeviceRGBColor(0.35, 0.35, 0.35));
            ts.Draw(gfx);
            gfx.PrimitiveComposer.End();
        }

        private void AdicionarMetadata()
        {
            var info = PdfDocument.Information;
            info[new org.pdfclown.objects.PdfName("ChaveAcesso")] = ViewModel.ChaveAcesso;
            info[new org.pdfclown.objects.PdfName("TipoDocumento")] = "DANFE";
            // O PDF Clown grava a data com o fuso da máquina ("zzz"): o instante sai do relógio UTC e vai para o
            // Kind local que ele espera. UtcNow puro gravaria a hora UTC com o offset local.
            info.CreationDate = DateTime.UtcNow.ToLocalTime();
            info.Title = "DANFE Simplificado - Etiqueta (Documento auxiliar da NFe)";
            info.Creator = _metadataCriador;
        }

        public void Salvar(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("O caminho do arquivo não pode ser vazio.", nameof(path));

            File.Save(path, SerializationModeEnum.Incremental);
        }

        public void Salvar(System.IO.Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            File.Save(new org.pdfclown.bytes.Stream(stream), SerializationModeEnum.Incremental);
        }

        public void Dispose()
        {
            if (_descartado) return;

            File.Dispose();
            _descartado = true;
        }
    }
}
