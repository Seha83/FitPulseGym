using FitPulse.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace FitPulse.DataAccess.Context
{
    // Uygulamadaki tüm tabloları ve aralarındaki ilişkileri SQLite veritabanına bağlayan EF Core bağlam sınıfıdır.
    public class GymDbContext : DbContext
    {
        // Veritabanı bağlantı adresini sınıf içinde saklar.
        private readonly string _connectionString;

        // Parametresiz çağrıldığında varsayılan uygulama veritabanı yolunu kullanarak bağlamı başlatır.
        public GymDbContext() : this(AppPaths.ConnectionString)
        {
        }

        // Dışarıdan verilen bağlantı dizesi boşsa varsayılan yolu, değilse verilen yolu ayarlar.
        public GymDbContext(string connectionString)
        {
            _connectionString = string.IsNullOrWhiteSpace(connectionString)
                ? AppPaths.ConnectionString
                : connectionString;
        }

        // Veritabanındaki on iki tabloyu temsil eden Entity Framework veri kümelerini tanımlar.
        public DbSet<Personel> Personeller { get; set; }
        public DbSet<Uye> Uyeler { get; set; }
        public DbSet<Antrenor> Antrenorler { get; set; }
        public DbSet<UyelikPaketi> UyelikPaketleri { get; set; }
        public DbSet<Uyelik> Uyelikler { get; set; }
        public DbSet<UyelikDondurma> UyelikDondurmalari { get; set; }
        public DbSet<Odeme> Odemeler { get; set; }
        public DbSet<GirisCikisKaydi> GirisCikisKayitlari { get; set; }
        public DbSet<VucutOlcumu> VucutOlcumleri { get; set; }
        public DbSet<GrupDersi> GrupDersleri { get; set; }
        public DbSet<DersKaydi> DersKayitlari { get; set; }
        public DbSet<AiProgramKaydi> AiProgramKayitlari { get; set; }

        // Bağlam henüz yapılandırılmamışsa SQLite veritabanı sağlayıcısını etkinleştirir.
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // Önceden başka bir sağlayıcı ayarlanmadıysa SQLite bağlantı dizesini tanımlar.
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlite(_connectionString);
            }
        }

        // Tüm tabloların adlarını, zorunlu alanlarını, benzersiz kısıtlarını ve yabancı anahtar ilişkilerini yapılandırır.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Personel tablosunun alan uzunluklarını ve benzersiz kullanıcı adı kuralını belirler.
            modelBuilder.Entity<Personel>(e =>
            {
                e.ToTable("Personeller");
                e.HasKey(x => x.Id);
                e.Property(x => x.KullaniciAdi).IsRequired().HasMaxLength(50);
                e.HasIndex(x => x.KullaniciAdi).IsUnique();
                e.Property(x => x.Ad).IsRequired().HasMaxLength(60);
                e.Property(x => x.Soyad).IsRequired().HasMaxLength(60);
                e.Property(x => x.SifreHash).IsRequired().HasMaxLength(256);
                e.Property(x => x.SifreSalt).IsRequired().HasMaxLength(128);
            });

            // Üye tablosunda üye kodu ve T.C. kimlik numarasının benzersiz olmasını sağlar.
            modelBuilder.Entity<Uye>(e =>
            {
                e.ToTable("Uyeler");
                e.HasKey(x => x.Id);
                e.Property(x => x.UyeKodu).IsRequired().HasMaxLength(25);
                e.HasIndex(x => x.UyeKodu).IsUnique();
                e.Property(x => x.TcKimlikNo).IsRequired().HasMaxLength(11);
                e.HasIndex(x => x.TcKimlikNo).IsUnique();
                e.Property(x => x.Ad).IsRequired().HasMaxLength(60);
                e.Property(x => x.Soyad).IsRequired().HasMaxLength(60);
                e.Property(x => x.Telefon).IsRequired().HasMaxLength(25);
            });

            // Antrenör tablosunun zorunlu ad, soyad ve uzmanlık alanı sınırlarını tanımlar.
            modelBuilder.Entity<Antrenor>(e =>
            {
                e.ToTable("Antrenorler");
                e.HasKey(x => x.Id);
                e.Property(x => x.Ad).IsRequired().HasMaxLength(60);
                e.Property(x => x.Soyad).IsRequired().HasMaxLength(60);
                e.Property(x => x.UzmanlikAlani).IsRequired().HasMaxLength(120);
            });

            // Üyelik paketi tablosunda paket adının zorunlu ve benzersiz olmasını yapılandırır.
            modelBuilder.Entity<UyelikPaketi>(e =>
            {
                e.ToTable("UyelikPaketleri");
                e.HasKey(x => x.Id);
                e.Property(x => x.PaketAdi).IsRequired().HasMaxLength(100);
                e.HasIndex(x => x.PaketAdi).IsUnique();
            });

            // Üyelik tablosunun üye ve paket tablolarıyla bire-çok ilişkilerini ve silme davranışlarını ayarlar.
            modelBuilder.Entity<Uyelik>(e =>
            {
                e.ToTable("Uyelikler");
                e.HasKey(x => x.Id);
                e.HasOne(x => x.Uye)
                    .WithMany(u => u.Uyelikler)
                    .HasForeignKey(x => x.UyeId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(x => x.Paket)
                    .WithMany(p => p.Uyelikler)
                    .HasForeignKey(x => x.PaketId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Üyelik dondurma kayıtlarının bağlı oldukları üyelik silindiğinde birlikte silinmesini tanımlar.
            modelBuilder.Entity<UyelikDondurma>(e =>
            {
                e.ToTable("UyelikDondurmalari");
                e.HasKey(x => x.Id);
                e.HasOne(x => x.Uyelik)
                    .WithMany(u => u.Dondurmalar)
                    .HasForeignKey(x => x.UyelikId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Ödeme tablosunun makbuz numarası tekilliğini ve üye, üyelik ile personel ilişkilerini kurar.
            modelBuilder.Entity<Odeme>(e =>
            {
                e.ToTable("Odemeler");
                e.HasKey(x => x.Id);
                e.Property(x => x.MakbuzNo).IsRequired().HasMaxLength(40);
                e.HasIndex(x => x.MakbuzNo).IsUnique();

                e.HasOne(x => x.Uye)
                    .WithMany(u => u.Odemeler)
                    .HasForeignKey(x => x.UyeId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(x => x.Uyelik)
                    .WithMany(u => u.Odemeler)
                    .HasForeignKey(x => x.UyelikId)
                    .OnDelete(DeleteBehavior.SetNull);

                e.HasOne(x => x.Personel)
                    .WithMany(p => p.TahsilEdilenOdemeler)
                    .HasForeignKey(x => x.PersonelId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Turnike giriş-çıkış tablosunda giriş zamanına indeks ekleyip üye ilişkisini tanımlar.
            modelBuilder.Entity<GirisCikisKaydi>(e =>
            {
                e.ToTable("GirisCikisKayitlari");
                e.HasKey(x => x.Id);
                e.HasIndex(x => x.GirisZamani);
                e.HasOne(x => x.Uye)
                    .WithMany(u => u.GirisCikisKayitlari)
                    .HasForeignKey(x => x.UyeId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Vücut ölçümü tablosunun üye ve ölçümü yapan antrenör ile bağlantılarını belirler.
            modelBuilder.Entity<VucutOlcumu>(e =>
            {
                e.ToTable("VucutOlcumleri");
                e.HasKey(x => x.Id);
                e.HasOne(x => x.Uye)
                    .WithMany(u => u.VucutOlcumleri)
                    .HasForeignKey(x => x.UyeId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(x => x.Antrenor)
                    .WithMany(a => a.YaptigiOlcumler)
                    .HasForeignKey(x => x.AntrenorId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Grup dersi tablosunda ders adını zorunlu kılar ve eğitmen antrenör ilişkisini tanımlar.
            modelBuilder.Entity<GrupDersi>(e =>
            {
                e.ToTable("GrupDersleri");
                e.HasKey(x => x.Id);
                e.Property(x => x.DersAdi).IsRequired().HasMaxLength(100);
                e.HasOne(x => x.Antrenor)
                    .WithMany(a => a.GrupDersleri)
                    .HasForeignKey(x => x.AntrenorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Bir üyenin aynı grup dersine birden fazla kez kaydolmasını engelleyen bileşik tekillik kuralını ekler.
            modelBuilder.Entity<DersKaydi>(e =>
            {
                e.ToTable("DersKayitlari");
                e.HasKey(x => x.Id);
                e.HasIndex(x => new { x.GrupDersiId, x.UyeId }).IsUnique();

                e.HasOne(x => x.GrupDersi)
                    .WithMany(d => d.Kayitlar)
                    .HasForeignKey(x => x.GrupDersiId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(x => x.Uye)
                    .WithMany(u => u.DersKayitlari)
                    .HasForeignKey(x => x.UyeId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Yapay zeka program kayıtlarını üye tablosuna isteğe bağlı olarak bağlar.
            modelBuilder.Entity<AiProgramKaydi>(e =>
            {
                e.ToTable("AiProgramKayitlari");
                e.HasKey(x => x.Id);
                e.HasOne(x => x.Uye)
                    .WithMany(u => u.AiProgramKayitlari)
                    .HasForeignKey(x => x.UyeId)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}
