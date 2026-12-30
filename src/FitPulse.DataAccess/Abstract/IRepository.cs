using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using FitPulse.Entities.Abstract;

namespace FitPulse.DataAccess.Abstract
{
    // Tüm veritabanı tabloları için temel ekleme, silme, güncelleme ve sorgulama işlemlerini tanımlayan genel repository arayüzüdür.
    public interface IRepository<T> where T : BaseEntity
    {
        // Verilen kimlik numarasına göre tek bir kaydı veritabanından getirir.
        T IdIleGetir(int id);
        // İsteğe bağlı filtreye göre tablodaki kayıtları liste olarak döner.
        List<T> TumunuGetir(Expression<Func<T, bool>> filtre = null);
        // Veritabanı üzerinde esnek LINQ sorguları kurabilmek için sorgulanabilir yapı döner.
        IQueryable<T> Sorgula();
        // Belirtilen koşula uyan en az bir kayıt olup olmadığını kontrol eder.
        bool VarMi(Expression<Func<T, bool>> filtre);
        // Tablodaki toplam veya koşula uyan kayıt sayısını hesaplar.
        int Sayi(Expression<Func<T, bool>> filtre = null);
        // Verilen yeni varlığı veritabanına eklenmek üzere işaretler.
        void Ekle(T varlik);
        // Birden fazla varlığı tek seferde veritabanına eklenmek üzere işaretler.
        void TopluEkle(IEnumerable<T> varliklar);
        // Mevcut bir varlığın değişikliklerini veritabanında güncellenmek üzere işaretler.
        void Guncelle(T varlik);
        // Verilen varlığı veritabanından silinmek üzere işaretler.
        void Sil(T varlik);
    }

    // Veritabanı işlemlerini tek bir işlem bütünlüğü altında yöneten Unit of Work arayüzüdür.
    public interface IUnitOfWork : IDisposable
    {
        // İstenen varlık türü için ilgili repository nesnesini verir.
        IRepository<T> Repository<T>() where T : BaseEntity;
        // Bekleyen tüm veritabanı değişikliklerini tek seferde kalıcı olarak kaydeder.
        int Kaydet();
    }
}
