using System;
using System.Collections.Generic;

namespace FitPulse.Business.Exceptions
{
    // Spor salonu iş kurallarına özel temel hata sınıfıdır.
    public class GymDomainException : Exception
    {
        // Yalnızca hata mesajı vererek özel iş kuralı hatası oluşturur.
        public GymDomainException(string mesaj) : base(mesaj) { }
        // Hata mesajı ve altta yatan iç hatayla birlikte iş kuralı hatası oluşturur.
        public GymDomainException(string mesaj, Exception icHata) : base(mesaj, icHata) { }
    }

    // Veri doğrulama kuralları ihlal edildiğinde fırlatılan hata sınıfıdır.
    public class DogrulamaException : GymDomainException
    {
        // Tespit edilen tüm doğrulama hata mesajlarını liste halinde tutar.
        public List<string> Hatalar { get; }

        // Doğrulama hata listesini tek bir metinde birleştirerek hata nesnesini oluşturur.
        public DogrulamaException(List<string> hatalar)
            : base(string.Join(Environment.NewLine, hatalar ?? new List<string>()))
        {
            Hatalar = hatalar ?? new List<string>();
        }
    }

    // Üyelik geçersiz, dondurulmuş veya süresi dolmuş olduğunda fırlatılan hata sınıfıdır.
    public class UyelikGecersizException : GymDomainException
    {
        // Üyelik kuralı ihlalini açıklayan mesajla hata nesnesi oluşturur.
        public UyelikGecersizException(string mesaj) : base(mesaj) { }
    }

    // Grup dersinin katılımcı kontenjanı dolduğunda fırlatılan hata sınıfıdır.
    public class KontenjanDoluException : GymDomainException
    {
        // Kontenjan doluluk bilgisini içeren mesajla hata nesnesi oluşturur.
        public KontenjanDoluException(string mesaj) : base(mesaj) { }
    }

    // Yapay zeka servis çağrılarında oluşan hataları temsil eden istisna sınıfıdır.
    public class AiServisException : GymDomainException
    {
        // Yapay zeka servisine ait hata mesajı ve isteğe bağlı iç hatayla nesne oluşturur.
        public AiServisException(string mesaj, Exception icHata = null) : base(mesaj, icHata) { }
    }
}
