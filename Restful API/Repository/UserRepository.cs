using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Restful_API.Models;

namespace Restful_API.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly IMongoCollection<UserDocument> _users;

        public UserRepository(IMongoDatabase database, IOptions<MongoDbSettings> settings)
        {
            _users = database.GetCollection<UserDocument>(settings.Value.UsersCollectionName);
        }

        public async Task<UserDocument?> GetByEmailAsync(string email) =>
            await _users.Find(u => u.Email.ToLower() == email.ToLower()).FirstOrDefaultAsync();

        public async Task<UserDocument?> GetByIdAsync(string id) =>
            await _users.Find(u => u.Id == id).FirstOrDefaultAsync();

        public async Task CreateAsync(UserDocument user) =>
            await _users.InsertOneAsync(user);

        public async Task UpdateAsync(string id, UserDocument user)
        {
            user.Id = id;
            await _users.ReplaceOneAsync(u => u.Id == id, user);
        }
    }
}