namespace Restful_API.Models
{
    public class MongoDbSettings
    {
        public string ConnectionString { get; set; } = string.Empty;
        public string DatabaseName { get; set; } = string.Empty;
        public string CourtsCollectionName { get; set; } = "courts";
        public string ClientsCollectionName { get; set; } = "clients";
        public string ReservationsCollectionName { get; set; } = "reservations";
        public string UsersCollectionName { get; set; } = "users";
    }
}
