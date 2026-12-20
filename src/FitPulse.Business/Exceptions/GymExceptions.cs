using System;
using System.Collections.Generic;

namespace FitPulse.Business.Exceptions
{
    /// <summary>
    /// Spor salonu iş kurallarına özel temel istisna sınıfı.
    /// </summary>
    public class GymDomainException : Exception
    {
        public GymDomainException(string mesaj) : base(mesaj) { }
        public GymDomainException(string mesaj, Exception icHata) : base(mesaj, icHata) { }
    }

    public class DogrulamaException : GymDomainException
    {
        public List<string> Hatalar { get; }

        public DogrulamaException(List<string> hatalar)
            : base(string.Join(Environment.NewLine, hatalar ?? new List<string>()))
        {
            Hatalar = hatalar ?? new List<string>();
        }
    }

    public class UyelikGecersizException : GymDomainException
    {
        public UyelikGecersizException(string mesaj) : base(mesaj) { }
    }

    public class KontenjanDoluException : GymDomainException
    {
        public KontenjanDoluException(string mesaj) : base(mesaj) { }
    }

    public class AiServisException : GymDomainException
    {
        public AiServisException(string mesaj, Exception icHata = null) : base(mesaj, icHata) { }
    }
}
