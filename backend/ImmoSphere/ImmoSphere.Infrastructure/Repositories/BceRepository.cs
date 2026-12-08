using System.Net;
using System.Text.Json;
using ImmoSphere.Domain.Exceptions.Auth;
using ImmoSphere.Domain.Repository;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Infrastructure.Repositories;

public class BceRepository(HttpClient http, ILogger<BceRepository> logger) : IBceRepository
{
    public async Task<BceCompany?> GetCompanyAsync(string bceNumber)
    {
        try
        {
            using var response = await http.GetAsync($"enterprises/{Uri.EscapeDataString(bceNumber)}");
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Busibee : statut HTTP {Status}.", (int)response.StatusCode);
                throw Unavailable();
            }

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = json.RootElement;
            if (root.GetProperty("meta").GetProperty("status").GetString() != "ok")
                throw Unavailable();

            var data = root.GetProperty("data");
            var returnedNumber = data.GetProperty("cbe_number").GetString();
            var status = data.GetProperty("status").GetString();
            if (returnedNumber != bceNumber || string.IsNullOrWhiteSpace(status))
                throw Unavailable();

            // Adapter le statut Busibee au contrat BCE utilisé dans le Domain.
            if (!string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
                return new BceCompany("IN", []);

            var codes = new List<string>();
            foreach (var activity in data.GetProperty("activities").EnumerateArray())
            {
                var code = activity.GetProperty("code").GetString();
                if (string.IsNullOrWhiteSpace(code)) throw Unavailable();
                codes.Add(code);
            }

            return new BceCompany("AC", codes);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or KeyNotFoundException)
        {
            logger.LogWarning("Réponse Busibee indisponible ou invalide ({Type}).", e.GetType().Name);
            throw Unavailable();
        }
    }

    private static RegisterException.BceUnavailableException Unavailable() =>
        new("La vérification BCE est momentanément indisponible.");
}
