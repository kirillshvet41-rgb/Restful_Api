using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Restful_API.Models;
using Restful_API.Repository;

namespace Restful_API.Repositories
{
    public class ClientRepository : IClientRepository
    {
        private readonly IMongoCollection<AthleteClientDocument> _collection;

        public ClientRepository(IMongoDatabase database, IOptions<MongoDbSettings> settings)
        {
            _collection = database.GetCollection<AthleteClientDocument>(settings.Value.ClientsCollectionName);
        }

        public async Task<List<AthleteClientDocument>> GetAllAsync() =>
            await _collection.Find(_ => true).ToListAsync();

        public async Task<AthleteClientDocument?> GetByIdAsync(string id) =>
            await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();

        public async Task CreateAsync(AthleteClientDocument entity) =>
            await _collection.InsertOneAsync(entity);

        public async Task<bool> UpdateAsync(string id, AthleteClientDocument entity)
        {
            entity.Id = id;
            var result = await _collection.ReplaceOneAsync(x => x.Id == id, entity);
            return result.MatchedCount > 0;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            var result = await _collection.DeleteOneAsync(x => x.Id == id);
            return result.DeletedCount > 0;
        }
    }
}