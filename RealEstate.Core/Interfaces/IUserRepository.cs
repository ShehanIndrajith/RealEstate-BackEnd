using RealEstate.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RealEstate.Core.Interfaces
{
    public interface IUserRepository
    {
        Task<User> GetByEmailAsync(string email);
        Task AddAsync(User user);
        Task SaveChangesAsync();
        Task<User> GetByIdAsync(int userId);
        Task<User> GetUserWithDetailsAsync(int userId);
        Task<User?> GetUserForProfileUpdateAsync(int userId);
        Task UpdateAsync(User user);
        Task<bool> DeleteUserAsync(int userId);
    }
}
