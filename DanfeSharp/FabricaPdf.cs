using org.pdfclown.files;

namespace DanfeSharp
{
    /// <summary>
    /// Cria os arquivos PDF do PDF Clown.
    /// O <see cref="org.pdfclown.Version"/> guarda as versões já vistas num dicionário estático sem sincronização.
    /// Quando os primeiros documentos do processo são criados em paralelo, a escrita concorrente nesse dicionário
    /// lança exceção ou o corrompe (nfe/DanfeSharp#61). O construtor estático, que o CLR executa uma única vez e
    /// antes de qualquer criação, preenche o dicionário; depois disso ele só é lido.
    /// </summary>
    internal static class FabricaPdf
    {
        private static readonly string[] VersoesPdf = { "1.0", "1.1", "1.2", "1.3", "1.4", "1.5", "1.6", "1.7", "2.0" };

        static FabricaPdf()
        {
            foreach (var versao in VersoesPdf)
            {
                org.pdfclown.Version.Get(versao);
            }
        }

        public static File CriarArquivo()
        {
            return new File();
        }
    }
}
