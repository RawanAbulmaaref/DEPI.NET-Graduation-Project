using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using TaskManagementSystem.BLL.DTOs.Webhooks;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class WebhookDispatchService : IWebhookDispatchService
{
    // One client for the whole process. The BLL project does not reference Microsoft.Extensions.Http,
    // so a typed IHttpClientFactory client can be wired from the PL project later without changing this API.
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(10),
    };

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<WebhookDeliveryResultDto> SendAsync(Webhook webhook, string eventName, object payload, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(webhook.TargetUrl))
            return new WebhookDeliveryResultDto(false, null, "The webhook has no target URL.", 0);

        if (!Uri.TryCreate(webhook.TargetUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return new WebhookDeliveryResultDto(false, null, "The target URL has to be an absolute http or https address.", 0);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = JsonContent.Create(new
                {
                    @event = eventName,
                    webhookId = webhook.Id,
                    webhookName = webhook.Name,
                    sentAt = DateTime.UtcNow,
                    data = payload,
                }, options: JsonOptions),
            };

            request.Headers.Add("X-TaskFlow-Event", eventName);

            using var response = await Client.SendAsync(request, cancellationToken);
            stopwatch.Stop();

            return new WebhookDeliveryResultDto(
                response.IsSuccessStatusCode,
                (int)response.StatusCode,
                response.IsSuccessStatusCode ? "Delivered." : $"The endpoint answered {(int)response.StatusCode}.",
                stopwatch.ElapsedMilliseconds);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            stopwatch.Stop();
            return new WebhookDeliveryResultDto(false, null, "The endpoint did not answer within 10 seconds.", stopwatch.ElapsedMilliseconds);
        }
        catch (HttpRequestException exception)
        {
            stopwatch.Stop();
            return new WebhookDeliveryResultDto(false, null, exception.Message, stopwatch.ElapsedMilliseconds);
        }
    }
}
