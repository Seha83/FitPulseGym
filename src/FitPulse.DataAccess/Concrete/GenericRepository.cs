using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using FitPulse.DataAccess.Abstract;
using FitPulse.DataAccess.Context;
using FitPulse.Entities.Abstract;
using Microsoft.EntityFrameworkCore;

namespace FitPulse.DataAccess.Concrete
{
    // OOP - Generic: Tüm tablolar için ortak ekle/sil/güncelle/listele yaptığımız yapı.
    public class GenericRepository<T> : IRepository<T> where T : BaseEntity
    {
        private readonly GymDbContext _context;
        private readonly DbSet<T> _dbSet;

        public GenericRepository(GymDbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        public T IdIleGetir(int id) => _dbSet.Find(id);

        // İsteğe bağlı filtreyle tablodaki kayıtları listelediğimiz metot.
        public List<T> TumunuGetir(Expression<Func<T, bool>> filtre = null)
        {
            return filtre == null ? _dbSet.ToList() : _dbSet.Where(filtre).ToList();
        }

        public IQueryable<T> Sorgula() => _dbSet.AsQueryable();

        public bool VarMi(Expression<Func<T, bool>> filtre) => _dbSet.Any(filtre);

        public int Sayi(Expression<Func<T, bool>> filtre = null)
        {
            return filtre == null ? _dbSet.Count() : _dbSet.Count(filtre);
        }

        // Yeni kayda oluşturulma tarihini ekleyip veritabanına gönderdiğimiz metot.
        public void Ekle(T varlik)
        {
            varlik.OlusturmaTarihi = DateTime.Now;
            _dbSet.Add(varlik);
        }

        public void TopluEkle(IEnumerable<T> varliklar)
        {
            _dbSet.AddRange(varliklar);
        }

        // Mevcut kaydın güncelleme tarihini işleyip değişiklikleri kaydettiğimiz metot.
        public void Guncelle(T varlik)
        {
            varlik.GuncellemeTarihi = DateTime.Now;
            _dbSet.Attach(varlik);
            _context.Entry(varlik).State = EntityState.Modified;
        }

        // Seçilen kaydı ilgili veritabanı tablosundan sildiğimiz metot.
        public void Sil(T varlik)
        {
            if (_context.Entry(varlik).State == EntityState.Detached)
                _dbSet.Attach(varlik);
            _dbSet.Remove(varlik);
        }
    }

    // Tasarım Deseni - Unit of Work: Tüm repository'leri tek DbContext üzerinden yönetip birlikte kaydettiğimiz sınıf.
    public class UnitOfWork : IUnitOfWork
    {
        private readonly GymDbContext _context;
        private readonly Dictionary<Type, object> _repositories = new Dictionary<Type, object>();

        public UnitOfWork(GymDbContext context)
        {
            _context = context;
        }

        // İstenen tablo için repository'yi oluşturup önbellekten döndürdüğümüz metot.
        public IRepository<T> Repository<T>() where T : BaseEntity
        {
            var type = typeof(T);
            if (!_repositories.TryGetValue(type, out var repo))
            {
                repo = new GenericRepository<T>(_context);
                _repositories[type] = repo;
            }
            return (IRepository<T>)repo;
        }

        // Yapılan tüm veritabanı değişikliklerini tek işlemde SQLite'a yazdığımız metot.
        public int Kaydet() => _context.SaveChanges();

        public void Dispose()
        {
            _context?.Dispose();
        }
    }
}
