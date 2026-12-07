using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Restful_API.Models;
using Restful_API.Repository;

namespace Restful_API.Repositories
{
    public class ReservationRepository : IReservationRepository
    {
        private readonly IMongoCollection<CourtReservationDocument> _collection;

        public ReservationRepository(IMongoDatabase database, IOptions<MongoDbSettings> settings)
        {
            _collection = database.GetCollection<CourtReservationDocument>(settings.Value.ReservationsCollectionName);
        }

        public async Task<List<CourtReservationDocument>> GetAllAsync() =>
            await _collection.Find(_ => true).ToListAsync();

        public async Task<CourtReservationDocument?> GetByIdAsync(string id) =>
            await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();

        public async Task<List<CourtReservationDocument>> GetByCourtAndPeriodAsync(
            string courtId, DateTime startTime, DateTime endTime)
        {
            var filter = Builders<CourtReservationDocument>.Filter.And(
                Builders<CourtReservationDocument>.Filter.Eq(x => x.SportCourtId, courtId),
                Builders<CourtReservationDocument>.Filter.Lt(x => x.StartTime, endTime)
            );

            return await _collection.Find(filter).ToListAsync();
        }

        public async Task CreateAsync(CourtReservationDocument entity) =>
            await _collection.InsertOneAsync(entity);

        public async Task<bool> UpdateAsync(string id, CourtReservationDocument entity)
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