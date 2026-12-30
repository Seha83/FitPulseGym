using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using FitPulse.Entities.Abstract;

namespace FitPulse.DataAccess.Abstract
{
    // OOP - Generic ve Arayüz: Tüm veritabanı tabloları için ortak ekle/sil/güncelle/listele şablonu.
    public interface IRepository<T> where T : BaseEntity
    {
        T IdIleGetir(int id);
        List<T> TumunuGetir(Expression<Func<T, bool>> filtre = null);
        IQueryable<T> Sorgula();
        bool VarMi(Expression<Func<T, bool>> filtre);
        int Sayi(Expression<Func<T, bool>> filtre = null);
        void Ekle(T varlik);
        void TopluEkle(IEnumerable<T> varliklar);
        void Guncelle(T varlik);
        void Sil(T varlik);
    }

    // Tasarım Deseni - Unit of Work: Birden fazla tablodaki değişiklikleri tek seferde kaydettiğimiz arayüz.
    public interface IUnitOfWork : IDisposable
    {
        IRepository<T> Repository<T>() where T : BaseEntity;
        int Kaydet();
    }
}
