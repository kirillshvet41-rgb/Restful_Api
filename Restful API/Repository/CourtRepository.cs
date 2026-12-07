using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Restful_API.Models;
using Restful_API.Repository;

namespace Restful_API.Repositories
{
    public class CourtRepository : ICourtRepository
    {
        private readonly IMongoCollection<SportCourtDocument> _collection;

        public CourtRepository(IMongoDatabase database, IOptions<MongoDbSettings> settings)
        {
            _collection = database.GetCollection<SportCourtDocument>(settings.Value.CourtsCollectionName);
        }

        public async Task<List<SportCourtDocument>> GetAllAsync() =>
            await _collection.Find(_ => true).ToListAsync();

        public async Task<SportCourtDocument?> GetByIdAsync(string id) =>
            await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();

        public async Task CreateAsync(SportCourtDocument entity) =>
            await _collection.InsertOneAsync(entity);

        public async Task<bool> UpdateAsync(string id, SportCourtDocument entity)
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