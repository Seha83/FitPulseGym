using System;
using System.Security.Cryptography;
using System.Text;

namespace FitPulse.DataAccess.Context
{
    // Kullanıcı parolalarını rastgele tuz ve SHA-256 algoritmasıyla güvenli biçimde özetleyen ve doğrulayan sınıftır.
    public static class PasswordHasher
    {
        // Verilen parola için rastgele tuz değeri üretip şifrelenmiş özetini ve tuzunu birlikte döner.
        public static (string Hash, string Salt) HashOlustur(string parola)
        {
            var saltBytes = new byte[16];
            // Kriptografik olarak güvenli rastgele baytlar üreterek tuz dizisini doldurur.
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            string salt = Convert.ToBase64String(saltBytes);
            string hash = Hesapla(parola, salt);
            return (hash, salt);
        }

        // Girilen parolanın veritabanındaki kayıtlı özet ve tuz bilgisiyle eşleşip eşleşmediğini kontrol eder.
        public static bool Dogrula(string parola, string kayitliHash, string kayitliSalt)
        {
            // Eksik veya boş giriş bilgisi varsa doğrulamayı doğrudan başarısız sayar.
            if (string.IsNullOrEmpty(parola) || string.IsNullOrEmpty(kayitliHash) || string.IsNullOrEmpty(kayitliSalt))
                return false;

            string hesaplanan = Hesapla(parola, kayitliSalt);
            return string.Equals(hesaplanan, kayitliHash, StringComparison.Ordinal);
        }

        // Tuz, parola ve uygulama sabitini birleştirip SHA-256 özetini Base64 metin olarak hesaplar.
        private static string Hesapla(string parola, string salt)
        {
            // SHA-256 nesnesi oluşturarak birleştirilmiş metnin kriptografik özetini üretir.
            using (var sha = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes($"{salt}:{parola}:FitPulse2026");
                var hashBytes = sha.ComputeHash(bytes);
                return Convert.ToBase64String(hashBytes);
            }
        }
    }
}
