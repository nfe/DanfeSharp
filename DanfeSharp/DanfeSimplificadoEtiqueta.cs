using DanfeSharp.Elementos;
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
    /// emissão, destinatário (nome, UF, CNPJ/CPF, IE quando existir), chave de acesso com código de barras e
    /// protocolo de autorização de uso. O valor total, opcional desde a v1.10, é impresso. Fonte de 6 pt ou mais e
    /// títulos dos campos em negrito e maiúsculas.</para>
    /// </summary>
    public class DanfeSimplificadoEtiqueta : IDisposable
    {
        /// <summary>Largura da etiqueta, em milímetros.</summary>
        public const float LarguraMm = 100;

        /// <summary>Altura da etiqueta, em milímetros.</summary>
        public const float AlturaMm = 150;

        /// <summary>Título obrigatório (NT 2020.004, item "Descrição").</summary>
        public const string Titulo = "DANFE SIMPLIFICADO - ETIQUETA";

        private const float Margem = 4;
        private const float AlturaTitulo = 8;
        private const float AlturaCodigoBarras = 15;
        private const float LarguraCodigoBarras = 80;
        private const float TamanhoMinimoFonte = 6;
        private const float AlturaCampo = 8;

        private readonly string _creditos;
        private readonly string _metadataCriador;
        private bool _foiGerado;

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
            _metadataCriador = metadataCriador ?? String.Format("{0} {1} - {2}", "DanfeSharp", System.Reflection.Assembly.GetExecutingAssembly().GetName().Version, "https://github.com/SilverCard/DanfeSharp");

            File = new File();
            PdfDocument = File.Document;

            var familia = StandardType1Font.FamilyEnum.Helvetica;
            var regular = new StandardType1Font(PdfDocument, familia, false, false);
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

            var titulo = new TextStack(new RectangleF(area.X, area.Y, area.Width, AlturaTitulo))
            {
                AlinhamentoHorizontal = AlinhamentoHorizontal.Centro,
                AlinhamentoVertical = AlinhamentoVertical.Centro
            }.AddLine(Titulo, EstiloPadrao.CriarFonteNegrito(11));
            titulo.Draw(gfx);

            var campos = MontarCampos(area.Width);
            campos.SetPosition(area.X, area.Y + AlturaTitulo);
            campos.Draw(gfx);

            var codigoBarras = new Barcode128C(ViewModel.ChaveAcesso, EstiloPadrao, LarguraCodigoBarras)
            {
                Width = area.Width,
                Height = AlturaCodigoBarras
            };
            codigoBarras.SetPosition(area.X, area.Y + AlturaTitulo + campos.Height);
            codigoBarras.Draw(gfx);

            var yCreditos = area.Y + AlturaTitulo + campos.Height + AlturaCodigoBarras + 1;
            gfx.DrawString(_creditos, new RectangleF(area.X, yCreditos, area.Width, 4), EstiloPadrao.CriarFonteItalico(TamanhoMinimoFonte), AlinhamentoHorizontal.Direita);

            // As marcas d'água ficam na área livre abaixo do conteúdo, para não cobrir o código de barras.
            var areaLivreTopo = yCreditos + 5;
            var areaLivre = new RectangleF(area.X, areaLivreTopo, area.Width, area.Bottom - areaLivreTopo);

            var marcas = new List<string[]>();
            if (ViewModel.TipoAmbiente == 2) marcas.Add(new[] { "SEM VALOR FISCAL", "AMBIENTE DE HOMOLOGAÇÃO" });
            if (ViewModel.IsCancelled) marcas.Add(new[] { "DOCUMENTO", "CANCELADO" });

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

            campos.Add(new Campo("EMITENTE", emitente.RazaoSocial, EstiloPadrao) { Height = AlturaCampo });
            campos.Add(new LinhaCampos(EstiloPadrao, largura, AlturaCampo)
                .ComCampo("CNPJ", Formatador.FormatarCpfCnpj(emitente.CnpjCpf))
                .ComCampo("INSCRIÇÃO ESTADUAL", emitente.Ie)
                .ComCampo("UF", emitente.EnderecoUf)
                .ComLarguras(40, 40, 20));

            campos.Add(new LinhaCampos(EstiloPadrao, largura, AlturaCampo)
                .ComCampo("TIPO DE OPERAÇÃO", TipoOperacao(ViewModel.TipoNF))
                .ComCampo("SÉRIE", ViewModel.NfSerie.ToString())
                .ComCampo("NÚMERO", ViewModel.NfNumero.ToString(Formatador.FormatoNumeroNF))
                .ComCampo("DATA DE EMISSÃO", ViewModel.DataHoraEmissao.Formatar())
                .ComLarguras(32, 12, 26, 30));

            campos.Add(new Campo("DESTINATÁRIO", destinatario.RazaoSocial, EstiloPadrao) { Height = AlturaCampo });
            campos.Add(new LinhaCampos(EstiloPadrao, largura, AlturaCampo)
                .ComCampo("CNPJ / CPF", Formatador.FormatarCpfCnpj(destinatario.CnpjCpf))
                .ComCampo("INSCRIÇÃO ESTADUAL", destinatario.Ie)
                .ComCampo("UF", destinatario.EnderecoUf)
                .ComLarguras(40, 40, 20));

            var valorTotal = ViewModel.CalculoImposto?.ValorTotalNota;
            campos.Add(new LinhaCampos(EstiloPadrao, largura, AlturaCampo)
                .ComCampo("VALOR TOTAL DA NF-E", valorTotal.HasValue ? $"R$ {valorTotal.Value.Formatar()}" : null)
                .ComCampo("PROTOCOLO DE AUTORIZAÇÃO DE USO", ViewModel.ProtocoloAutorizacao)
                .ComLarguras(40, 60));

            var contingencia = ViewModel.TextoReservadoFisco();
            if (!string.IsNullOrWhiteSpace(contingencia))
            {
                campos.Add(new Campo("DADOS DA CONTINGÊNCIA", contingencia.Replace("\r", " ").Replace("\n", " ").Trim(), EstiloPadrao) { Height = AlturaCampo });
            }

            campos.Add(new Campo("CHAVE DE ACESSO", Formatador.FormatarChaveAcesso(ViewModel.ChaveAcesso), EstiloPadrao, AlinhamentoHorizontal.Centro) { Height = AlturaCampo });

            return campos;
        }

        /// <summary>tpNF (B11): 0 = entrada, 1 = saída.</summary>
        internal static string TipoOperacao(int tipoNf) => tipoNf == 0 ? "0 - ENTRADA" : "1 - SAÍDA";

        private void DesenharMarcaDagua(Gfx gfx, RectangleF retangulo, string linha1, string linha2)
        {
            var ts = new TextStack(retangulo) { AlinhamentoVertical = AlinhamentoVertical.Centro, AlinhamentoHorizontal = AlinhamentoHorizontal.Centro, LineHeightScale = 0.9F }
                .AddLine(linha1, EstiloPadrao.CriarFonteRegular(16))
                .AddLine(linha2, EstiloPadrao.CriarFonteRegular(16));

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
            info.CreationDate = DateTime.Now;
            info.Title = "DANFE Simplificado - Etiqueta (Documento auxiliar da NFe)";
            info.Creator = _metadataCriador;
        }

        public void Salvar(String path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentException("O caminho do arquivo não pode ser vazio.", nameof(path));

            File.Save(path, SerializationModeEnum.Incremental);
        }

        public void Salvar(System.IO.Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            File.Save(new org.pdfclown.bytes.Stream(stream), SerializationModeEnum.Incremental);
        }

        #region IDisposable Support
        private bool _disposedValue = false;

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposedValue)
            {
                if (disposing)
                {
                    File.Dispose();
                }

                _disposedValue = true;
            }
        }

        public void Dispose()
        {
            Dispose(true);
        }
        #endregion
    }
}
