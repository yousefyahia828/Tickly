using FluentEmail.Core;
using FluentEmail.Core.Models;
using ISender = FluentEmail.Core.Interfaces.ISender;

namespace Tickly.Api.Common.Email;

internal sealed class BrevoSender(
    HttpClient httpClient,
    IConfiguration configuration) : ISender
{
    public SendResponse Send(IFluentEmail email, CancellationToken? token = null)
        => SendAsync(email, token).GetAwaiter().GetResult();

    public async Task<SendResponse> SendAsync(IFluentEmail email, CancellationToken? token = null)
    {
        var result = new SendResponse();
        var data = email.Data;

        static Dictionary<string, string> Contact(Address a)
        {
            var contact = new Dictionary<string, string> { ["email"] = a.EmailAddress };
            if (!string.IsNullOrWhiteSpace(a.Name))
            {
                contact["name"] = a.Name;
            }
            return contact;
        }

        var payload = new Dictionary<string, object>
        {
            ["sender"] = Contact(data.FromAddress),
            ["to"] = data.ToAddresses.Select(Contact).ToArray(),
            ["subject"] = data.Subject,
            [data.IsHtml ? "htmlContent" : "textContent"] = data.Body
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "v3/smtp/email")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Add("api-key", configuration["Email:BrevoApiKey"]);

        try
        {
            using var response = await httpClient.SendAsync(request, token ?? CancellationToken.None);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                result.ErrorMessages.Add($"Brevo returned {(int)response.StatusCode}: {body}");
            }
        }
        catch (Exception ex)
        {
            result.ErrorMessages.Add(ex.Message);
        }

        return result;
    }
}