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
    // Tüm varlıklar için ortak veritabanı işlemlerini Entity Framework Core üzerinden gerçekleştiren genel repository sınıfıdır.
    public class GenericRepository<T> : IRepository<T> where T : BaseEntity
    {
        // Veritabanı bağlamını ve ilgili tabloya erişimi sağlayan alanları tutar.
        private readonly GymDbContext _context;
        private readonly DbSet<T> _dbSet;

        // Veritabanı bağlamını alır ve işlem yapılacak tabloyu hazırlar.
        public GenericRepository(GymDbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        // Birincil anahtar değerine göre tek bir kaydı hızlıca bulup döner.
        public T IdIleGetir(int id) => _dbSet.Find(id);

        // Filtre verilmemişse tüm kayıtları, verilmişse yalnızca koşula uyanları liste halinde getirir.
        public List<T> TumunuGetir(Expression<Func<T, bool>> filtre = null)
        {
            return filtre == null ? _dbSet.ToList() : _dbSet.Where(filtre).ToList();
        }

        // Dışarıdan ek LINQ filtreleri ve sıralamaları eklenebilmesi için tabloyu sorgulanabilir olarak sunar.
        public IQueryable<T> Sorgula() => _dbSet.AsQueryable();

        // Verilen koşula uyan herhangi bir kayıt bulunup bulunmadığını doğrular.
        public bool VarMi(Expression<Func<T, bool>> filtre) => _dbSet.Any(filtre);

        // Filtre yoksa tüm tablonun, varsa koşula uyan kayıtların adedini döner.
        public int Sayi(Expression<Func<T, bool>> filtre = null)
        {
            return filtre == null ? _dbSet.Count() : _dbSet.Count(filtre);
        }

        // Yeni kaydın oluşturulma tarihini şimdiki zaman olarak atayıp tabloya ekler.
        public void Ekle(T varlik)
        {
            varlik.OlusturmaTarihi = DateTime.Now;
            _dbSet.Add(varlik);
        }

        // Gönderilen koleksiyondaki tüm varlıkları toplu olarak tabloya ekler.
        public void TopluEkle(IEnumerable<T> varliklar)
        {
            _dbSet.AddRange(varliklar);
        }

        // Varlığın güncelleme tarihini yeniler ve değiştirilmiş olarak işaretler.
        public void Guncelle(T varlik)
        {
            varlik.GuncellemeTarihi = DateTime.Now;
            _dbSet.Attach(varlik);
            _context.Entry(varlik).State = EntityState.Modified;
        }

        // Verilen varlığı veritabanından silinmek üzere tablodan kaldırır.
        public void Sil(T varlik)
        {
            // Kayıt bağlam tarafından takip edilmiyorsa silmeden önce bağlama ekler.
            if (_context.Entry(varlik).State == EntityState.Detached)
                _dbSet.Attach(varlik);
            _dbSet.Remove(varlik);
        }
    }

    // Repository örneklerini tek bir veritabanı bağlamı üzerinde yöneten Unit of Work sınıfıdır.
    public class UnitOfWork : IUnitOfWork
    {
        // Veritabanı bağlamını ve oluşturulan repository nesnelerini önbellekte saklayan alanları tanımlar.
        private readonly GymDbContext _context;
        private readonly Dictionary<Type, object> _repositories = new Dictionary<Type, object>();

        // Kullanılacak veritabanı bağlamını sınıf alanına atar.
        public UnitOfWork(GymDbContext context)
        {
            _context = context;
        }

        // İstenen türdeki repository örneğini önbellekten getirir veya yoksa yeni oluşturur.
        public IRepository<T> Repository<T>() where T : BaseEntity
        {
            var type = typeof(T);
            // Bu varlık türü için daha önce repository oluşturulmadıysa yenisini üretip sözlüğe kaydeder.
            if (!_repositories.TryGetValue(type, out var repo))
            {
                repo = new GenericRepository<T>(_context);
                _repositories[type] = repo;
            }
            return (IRepository<T>)repo;
        }

        // Bağlamdaki tüm ekleme, güncelleme ve silme işlemlerini veritabanına kalıcı olarak yazar.
        public int Kaydet() => _context.SaveChanges();

        // İşlem bittiğinde veritabanı bağlantısını ve bellek kaynaklarını serbest bırakır.
        public void Dispose()
        {
            _context?.Dispose();
        }
    }
}
