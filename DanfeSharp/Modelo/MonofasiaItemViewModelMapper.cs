using DanfeSharp.Esquemas.NFe;
using System;
using System.Collections.Generic;

namespace DanfeSharp.Modelo
{
    /// <summary>
    /// Monofasia do item (gIBSCBSMono) para o DANFE RTC (NT 2026.010, item 4.4): cada subgrupo informado vira uma
    /// parcela com a base e a alíquota do próprio grupo, no lugar das alíquotas gerais. Chamado pelo
    /// <see cref="ReformaTributariaViewModelMapper" />.
    /// </summary>
    internal static class MonofasiaItemViewModelMapper
    {
        internal static void Mapear(List<TributoMonofasicoItem> parcelas, GrupoIBSCBSMono mono, String unidade)
        {
            var ibsAdRem = mono.gIBSMonoAdRem;
            if (ibsAdRem?.gMonoPadrao != null)
                parcelas.Add(AdRem("IBS MONO", ibsAdRem.gMonoPadrao.qBCMono, ibsAdRem.gMonoPadrao.adRemIBS, ibsAdRem.gMonoPadrao.vIBSMono, unidade));
            if (ibsAdRem?.gMonoReten != null)
                parcelas.Add(AdRem("IBS MONO RETEN", ibsAdRem.gMonoReten.qBCMonoReten, ibsAdRem.gMonoReten.adRemIBSReten, ibsAdRem.gMonoReten.vIBSMonoReten, unidade));

            var ibsAdValorem = mono.gIBSMonoAdValorem;
            if (ibsAdValorem?.gMonoPadrao != null)
            {
                var padrao = ibsAdValorem.gMonoPadrao;
                parcelas.Add(AdValorem("IBS UF MONO", padrao.vBCMono, padrao.pAliqMonoUF, padrao.vIBSMonoUF));
                parcelas.Add(AdValorem("IBS MUN MONO", padrao.vBCMono, padrao.pAliqMonoMun, padrao.vIBSMonoMun));
            }
            if (ibsAdValorem?.gMonoReten != null)
                parcelas.Add(AdValorem("IBS MONO RETEN", ibsAdValorem.gMonoReten.vBCMonoReten, ibsAdValorem.gMonoReten.pAliqMonoReten, ibsAdValorem.gMonoReten.vIBSMonoReten ?? 0));

            var cbsAdRem = mono.gCBSMonoAdRem;
            if (cbsAdRem?.gMonoPadrao != null)
                parcelas.Add(AdRem("CBS MONO", cbsAdRem.gMonoPadrao.qBCMono, cbsAdRem.gMonoPadrao.adRemCBS, cbsAdRem.gMonoPadrao.vCBSMono, unidade));
            if (cbsAdRem?.gMonoReten != null)
                parcelas.Add(AdRem("CBS MONO RETEN", cbsAdRem.gMonoReten.qBCMonoReten, cbsAdRem.gMonoReten.adRemCBSReten, cbsAdRem.gMonoReten.vCBSMonoReten, unidade));

            var cbsAdValorem = mono.gCBSMonoAdValorem;
            if (cbsAdValorem?.gMonoPadrao != null)
                parcelas.Add(AdValorem("CBS MONO", cbsAdValorem.gMonoPadrao.vBCMono, cbsAdValorem.gMonoPadrao.pAliqMonoCBS, cbsAdValorem.gMonoPadrao.vCBSMono));
            if (cbsAdValorem?.gMonoReten != null)
                parcelas.Add(AdValorem("CBS MONO RETEN", cbsAdValorem.gMonoReten.vBCMonoReten, cbsAdValorem.gMonoReten.pAliqMonoReten, cbsAdValorem.gMonoReten.vCBSMonoReten ?? 0));
        }

        private static TributoMonofasicoItem AdRem(String tributo, double quantidade, double aliquotaPorUnidade, double valor, String unidade) =>
            new TributoMonofasicoItem(tributo, quantidade, aliquotaPorUnidade, valor, adRem: true, unidade: unidade);

        private static TributoMonofasicoItem AdValorem(String tributo, double baseCalculo, double aliquota, double valor) =>
            new TributoMonofasicoItem(tributo, baseCalculo, aliquota, valor, adRem: false);
    }
}
