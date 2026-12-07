using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

public class Post
{
    public int UserId { get; set; }
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}

class Program
{
    private static readonly HttpClient _http = new HttpClient
    {
        BaseAddress = new Uri("https://jsonplaceholder.typicode.com"),
        Timeout = TimeSpan.FromSeconds(15)
    };

    static async Task Main()
    {
        try
        {
            Console.WriteLine("Надсилання GET-запиту...");

            var response = await _http.GetAsync("/posts/1");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            Console.WriteLine("Отримано JSON:\n" + json);

            var post = JsonSerializer.Deserialize<Post>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (post != null)
            {
                Console.WriteLine("\n=== Результат парсингу ===");
                Console.WriteLine($"ID: {post.Id}");
                Console.WriteLine($"UserID: {post.UserId}");
                Console.WriteLine($"Title: {post.Title}");
                Console.WriteLine($"Body: {post.Body}");
            }
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"Помилка HTTP: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Помилка: {ex.Message}");
        }
    }
}