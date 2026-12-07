using System;
using System.Xml.Serialization;

namespace DanfeSharp.Esquemas.NFe
{
    /// <summary>
    /// Monofasia do IBS e da CBS no item (TMonofasia, PL_010i): grupos Ad Rem (base em quantidade, alíquota por
    /// unidade) e Ad Valorem (base em valor, alíquota percentual), cada um com o padrão e a retenção. Só os campos
    /// que o DANFE imprime (NT 2026.010, item 4.4); gMonoRet e gpBioDiferenca não têm base nem alíquota.
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class GrupoIBSCBSMono
    {
        public MonoIBSAdRem gIBSMonoAdRem { get; set; }
        public MonoIBSAdValorem gIBSMonoAdValorem { get; set; }
        public MonoCBSAdRem gCBSMonoAdRem { get; set; }
        public MonoCBSAdValorem gCBSMonoAdValorem { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonoIBSAdRem
    {
        public MonoIBSAdRemPadrao gMonoPadrao { get; set; }
        public MonoIBSAdRemReten gMonoReten { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonoIBSAdRemPadrao
    {
        public double qBCMono { get; set; }
        public double adRemIBS { get; set; }
        public double vIBSMono { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonoIBSAdRemReten
    {
        public double qBCMonoReten { get; set; }
        public double adRemIBSReten { get; set; }
        public double vIBSMonoReten { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonoIBSAdValorem
    {
        public MonoIBSAdValoremPadrao gMonoPadrao { get; set; }
        public MonoAdValoremReten gMonoReten { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonoIBSAdValoremPadrao
    {
        public double vBCMono { get; set; }
        public double pAliqMonoUF { get; set; }
        public double vIBSMonoUF { get; set; }
        public double pAliqMonoMun { get; set; }
        public double vIBSMonoMun { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonoCBSAdRem
    {
        public MonoCBSAdRemPadrao gMonoPadrao { get; set; }
        public MonoCBSAdRemReten gMonoReten { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonoCBSAdRemPadrao
    {
        public double qBCMono { get; set; }
        public double adRemCBS { get; set; }
        public double vCBSMono { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonoCBSAdRemReten
    {
        public double qBCMonoReten { get; set; }
        public double adRemCBSReten { get; set; }
        public double vCBSMonoReten { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonoCBSAdValorem
    {
        public MonoCBSAdValoremPadrao gMonoPadrao { get; set; }
        public MonoAdValoremReten gMonoReten { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonoCBSAdValoremPadrao
    {
        public double vBCMono { get; set; }
        public double pAliqMonoCBS { get; set; }
        public double vCBSMono { get; set; }
    }

    /// <summary>
    /// Retenção Ad Valorem (gMonoReten): mesmas tags no IBS e na CBS, exceto o valor (vIBSMonoReten/vCBSMonoReten).
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonoAdValoremReten
    {
        public double vBCMonoReten { get; set; }
        public double pAliqMonoReten { get; set; }
        public double? vIBSMonoReten { get; set; }
        public double? vCBSMonoReten { get; set; }
    }
}
