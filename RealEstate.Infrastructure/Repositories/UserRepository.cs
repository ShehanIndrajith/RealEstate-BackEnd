using Microsoft.EntityFrameworkCore;
using RealEstate.Core.Entities;
using RealEstate.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RealEstate.Infrastructure.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly RealEstateDbContext _context;

        public UserRepository(RealEstateDbContext context)
        {
            _context = context;
        }

        public async Task<User> GetByEmailAsync(string email)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task AddAsync(User user)
        {
            await _context.Users.AddAsync(user);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<User> GetByIdAsync(int userId)
        {
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserID == userId);
        }

        public async Task<User> GetUserWithDetailsAsync(int userId)
        {
            return await _context.Users
         .Include(u => u.Agent)                       // Will be null if Agent doesn't exist
             .ThenInclude(a => a.AgentExpertise)      // Safe: only if Agent exists
         .Include(u => u.Agent)
             .ThenInclude(a => a.AgentStats)          // Safe: only if Agent exists
         .Include(u => u.Agent)
             .ThenInclude(a => a.Properties)          // Safe: only if Agent exists
         .Include(u => u.Builder)                      // Will be null if Builder doesn't exist
             .ThenInclude(b => b.BuilderStats)        // Safe: only if Builder exists
         .FirstOrDefaultAsync(u => u.UserID == userId);
        }

        public async Task<User?> GetUserForProfileUpdateAsync(int userId)
        {
            return await _context.Users
                .Include(u => u.Agent)
                    .ThenInclude(a => a.AgentExpertise)
                .Include(u => u.Builder)
                .FirstOrDefaultAsync(u => u.UserID == userId);
        }

        public async Task UpdateAsync(User user)
        {
            // The entity is already tracked (loaded via GetUserForProfileUpdateAsync); calling
            // Update() would mark every related row as modified, so just save the tracked changes.
            if (_context.Entry(user).State == EntityState.Detached)
                _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }

        public Task<bool> DeleteUserAsync(int userId)
        {
            return EntityGraphDeleter.DeleteUserAsync(_context, userId);
        }
    }
}
