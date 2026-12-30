using System;
using System.Collections.Generic;

namespace FitPulse.Business.Exceptions
{
    // OOP - Kalıtım: Spor salonu iş kurallarına özel tüm hataların türediği temel istisna sınıfı.
    public class GymDomainException : Exception
    {
        public GymDomainException(string mesaj) : base(mesaj) { }
        public GymDomainException(string mesaj, Exception icHata) : base(mesaj, icHata) { }
    }

    // Form ve nesne doğrulama hatalarını liste halinde taşıyan özel hata sınıfı.
    public class DogrulamaException : GymDomainException
    {
        public List<string> Hatalar { get; }

        public DogrulamaException(List<string> hatalar)
            : base(string.Join(Environment.NewLine, hatalar ?? new List<string>()))
        {
            Hatalar = hatalar ?? new List<string>();
        }
    }

    // Turnikede süresi dolmuş veya dondurulmuş üyelik tespit edildiğinde fırlatılan hata sınıfı.
    public class UyelikGecersizException : GymDomainException
    {
        public UyelikGecersizException(string mesaj) : base(mesaj) { }
    }

    // Grup dersi kontenjanı dolduğunda yeni kaydı engellemek için fırlatılan hata sınıfı.
    public class KontenjanDoluException : GymDomainException
    {
        public KontenjanDoluException(string mesaj) : base(mesaj) { }
    }

    // Bulut yapay zeka API bağlantısı veya yanıtı başarısız olduğunda fırlatılan hata sınıfı.
    public class AiServisException : GymDomainException
    {
        public AiServisException(string mesaj, Exception icHata = null) : base(mesaj, icHata) { }
    }
}
