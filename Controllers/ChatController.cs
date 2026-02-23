using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace AzureCarRental.Controllers // ⚠️ À CHANGER !
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;

        public ChatController(IConfiguration configuration)
        {
            _configuration = configuration;
            _httpClient = new HttpClient();
        }

        [HttpPost]
public async Task<IActionResult> ParlerAvecIA([FromBody] ChatRequest request)
{
    try
    {
        var apiKey = _configuration["Gemini:ApiKey"];
        
        // Sécurité : on vérifie si la clé a bien été lue !
        if (string.IsNullOrEmpty(apiKey)) {
            return StatusCode(500, "Le code C# n'arrive pas à lire la clé dans appsettings !");
        }

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";



        // 1. On crée le "cerveau" de l'IA avec toutes les infos de ton site
        string consignesDuSite = @"
        Tu es l'assistant virtuel officiel de 'RentCar', une agence de location de voitures premium.
        Ton rôle est d'accueillir les clients, de répondre à leurs questions de manière polie, professionnelle et concise.
        Voici ce que tu dois savoir sur l'agence :
        - ne réponds a aucun message si il s'agit pas du Maroc
        ";

        // 2. On ajoute ces consignes dans la requête envoyée à Google (system_instruction)
        var payload = new
        {
            system_instruction = new { parts = new[] { new { text = consignesDuSite } } },
            contents = new[] { new { parts = new[] { new { text = request.Message } } } }
        };

        //var payload = new { contents = new[] { new { parts = new[] { new { text = request.Message } } } } };
        var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(url, content);
        var responseString = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode) {
            return StatusCode(500, $"Google a refusé l'accès. Raison : {responseString}");
        }

        using JsonDocument doc = JsonDocument.Parse(responseString);
        var texteDeLIA = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text").GetString();

        return Ok(new { reply = texteDeLIA });
    }
    catch (Exception ex)
    {
        // S'il y a un plantage C#, on renvoie l'erreur exacte !
        return StatusCode(500, $"CRASH C# : {ex.Message}");
    }
}
    }

    public class ChatRequest
    {
        public string? Message { get; set; }
    }
}