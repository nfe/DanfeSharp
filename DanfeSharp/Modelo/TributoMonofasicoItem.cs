using System;

namespace DanfeSharp.Modelo
{
    /// <summary>
    /// Uma parcela monofásica do IBS ou da CBS no item (grupo gIBSCBSMono), para o quadro de produtos do DANFE RTC
    /// (NT 2026.010, item 4.4). Ad Rem: base em quantidade e alíquota por unidade, sem "%". Ad Valorem: base em
    /// valor e alíquota percentual.
    /// </summary>
    public sealed class TributoMonofasicoItem
    {
        public TributoMonofasicoItem(String tributo, double baseCalculo, double aliquota, double valor, Boolean adRem, String unidade = null)
        {
            Tributo = tributo;
            Base = baseCalculo;
            Aliquota = aliquota;
            Valor = valor;
            AdRem = adRem;
            Unidade = unidade;
        }

        /// <summary>Rótulo impresso (por exemplo, "IBS MONO" ou "CBS MONO RETEN").</summary>
        public String Tributo { get; }

        /// <summary>Base: quantidade (qBCMono/qBCMonoReten) no Ad Rem, valor (vBCMono/vBCMonoReten) no Ad Valorem.</summary>
        public double Base { get; }

        /// <summary>Alíquota: valor por unidade (adRem*) no Ad Rem, percentual (pAliqMono*) no Ad Valorem.</summary>
        public double Aliquota { get; }

        /// <summary>Valor do tributo monofásico da parcela.</summary>
        public double Valor { get; }

        /// <summary>A parcela é Ad Rem (base quantitativa, alíquota por unidade).</summary>
        public Boolean AdRem { get; }

        /// <summary>Unidade tributável do item (uTrib), impressa com a base e a alíquota Ad Rem.</summary>
        public String Unidade { get; }
    }
}
