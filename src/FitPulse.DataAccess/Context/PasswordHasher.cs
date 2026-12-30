using System;
using System.Security.Cryptography;
using System.Text;

namespace FitPulse.DataAccess.Context
{
    // Güvenlik: Kullanıcı şifrelerini açık metin yerine SHA-256 ve rastgele tuz (salt) ile sakladığımız sınıf.
    public static class PasswordHasher
    {
        // Yeni şifre için rastgele salt üretip geri döndürülemez özetini çıkardığımız metot.
        public static (string Hash, string Salt) HashOlustur(string parola)
        {
            var saltBytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            string salt = Convert.ToBase64String(saltBytes);
            string hash = Hesapla(parola, salt);
            return (hash, salt);
        }

        // Giriş ekranında girilen şifreyi veritabanındaki hash ile karşılaştırıp doğruladığımız metot.
        public static bool Dogrula(string parola, string kayitliHash, string kayitliSalt)
        {
            if (string.IsNullOrEmpty(parola) || string.IsNullOrEmpty(kayitliHash) || string.IsNullOrEmpty(kayitliSalt))
                return false;

            string hesaplanan = Hesapla(parola, kayitliSalt);
            return string.Equals(hesaplanan, kayitliHash, StringComparison.Ordinal);
        }

        // Parola ve salt değerini birleştirip SHA-256 özetini hesapladığımız yardımcı metot.
        private static string Hesapla(string parola, string salt)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes($"{salt}:{parola}:FitPulse2026");
                var hashBytes = sha.ComputeHash(bytes);
                return Convert.ToBase64String(hashBytes);
            }
        }
    }
}
