using Restful_API.Models;

namespace Restful_API.Repositories
{
    public interface IUserRepository
    {
        Task<UserDocument?> GetByEmailAsync(string email);
        Task<UserDocument?> GetByIdAsync(string id);
        Task CreateAsync(UserDocument user);
        Task UpdateAsync(string id, UserDocument user);
    }
}