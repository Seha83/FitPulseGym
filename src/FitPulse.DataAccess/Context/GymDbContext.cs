using FitPulse.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace FitPulse.DataAccess.Context
{
    // EF Core - SQLite: Veritabanındaki 12 tabloyu ve aralarındaki ilişkileri kurduğumuz sınıf.
    public class GymDbContext : DbContext
    {
        private readonly string _connectionString;

        public GymDbContext() : this(AppPaths.ConnectionString)
        {
        }

        public GymDbContext(string connectionString)
        {
            _connectionString = string.IsNullOrWhiteSpace(connectionString)
                ? AppPaths.ConnectionString
                : connectionString;
        }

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

        // Veritabanı motoru olarak SQLite bağlantısını tanımladığımız metot.
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlite(_connectionString);
            }
        }

        // Tablo isimlerini, benzersiz alanları ve yabancı anahtar (Foreign Key) ilişkilerini kurduğumuz metot.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Kullanıcı, üye, antrenör ve üyelik paketi tablolarının kurallarını tanımladığımız kısım.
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

            modelBuilder.Entity<Antrenor>(e =>
            {
                e.ToTable("Antrenorler");
                e.HasKey(x => x.Id);
                e.Property(x => x.Ad).IsRequired().HasMaxLength(60);
                e.Property(x => x.Soyad).IsRequired().HasMaxLength(60);
                e.Property(x => x.UzmanlikAlani).IsRequired().HasMaxLength(120);
            });

            modelBuilder.Entity<UyelikPaketi>(e =>
            {
                e.ToTable("UyelikPaketleri");
                e.HasKey(x => x.Id);
                e.Property(x => x.PaketAdi).IsRequired().HasMaxLength(100);
                e.HasIndex(x => x.PaketAdi).IsUnique();
            });

            // Üyelik, dondurma ve ödeme tabloları arasındaki ilişkileri bağladığımız kısım.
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

            modelBuilder.Entity<UyelikDondurma>(e =>
            {
                e.ToTable("UyelikDondurmalari");
                e.HasKey(x => x.Id);
                e.HasOne(x => x.Uyelik)
                    .WithMany(u => u.Dondurmalar)
                    .HasForeignKey(x => x.UyelikId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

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

            // Turnike giriş-çıkış ve vücut ölçümü kayıtlarını üyelere bağladığımız kısım.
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

            // Grup dersleri, ders kayıtları ve yapay zeka program geçmişi tablolarını bağladığımız kısım.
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
