
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Domain.Exceptions;
using CleanArchitecture.Domain.Interfaces;
using CleanArchitecture.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace CleanArchitecture.Infrastructure.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly ApplicationDbContext _context;

        public ProductRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Product> GetByIdAsync(int id)
        {
            try
            {
                return await _context.Products.FindAsync(id);
            }
            catch (Exception ex) when (IsDbRelated(ex))
            {
                throw new DbConnectionException(ex);
            }
        }

        public async Task<IEnumerable<Product>> GetAllAsync()
        {
            try
            {
                return await _context.Products.ToListAsync();
            }
            catch (Exception ex) when (IsDbRelated(ex))
            {
                throw new DbConnectionException(ex);
            }
        }

        public async Task<Product> AddAsync(Product product)
        {
            try
            {
                await _context.Products.AddAsync(product);
                await _context.SaveChangesAsync();
                return product;
            }
            catch (Exception ex) when (IsDbRelated(ex))
            {
                throw new DbConnectionException(ex);
            }
        }

        public async Task UpdateAsync(Product product)
        {
            try
            {
                _context.Products.Update(product);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex) when (IsDbRelated(ex))
            {
                throw new DbConnectionException(ex);
            }
        }

        public async Task DeleteAsync(int id)
        {
            try
            {
                var product = await GetByIdAsync(id);
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex) when (IsDbRelated(ex))
            {
                throw new DbConnectionException(ex);
            }
        }

        private static bool IsDbRelated(Exception ex) =>
            ex is DbException or DbUpdateException ||
            (ex.InnerException is not null && IsDbRelated(ex.InnerException));
    }
}
