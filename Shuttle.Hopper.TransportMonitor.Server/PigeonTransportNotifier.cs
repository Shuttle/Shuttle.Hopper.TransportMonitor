using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using Shuttle.Contract;
using Shuttle.Pigeon.Messages;
using Shuttle.Pigeon.Messages.v1;

namespace Shuttle.Hopper.TransportMonitor.Server;

public class PigeonTransportNotifier(IOptions<TransportMonitorOptions> transportMonitorOptions, IOptions<PigeonOptions> pigeonOptions) : ITransportNotifier
{
    private const int RecipientTypeTo = 0;

    public async Task NotifyAsync(IHandlerContext context, IReadOnlyCollection<string> transportUris, CancellationToken cancellationToken = default)
    {
        Guard.AgainstNull(context);
        Guard.AgainstNull(transportUris);

        if (transportUris.Count == 0)
        {
            return;
        }

        var environment = transportMonitorOptions.Value.Environment;
        var html = new StringBuilder();

        html.Append($"<h3>These '{WebUtility.HtmlEncode(environment)}' transports are not empty:</h3>");
        html.Append("<ul>");

        foreach (var transportUri in transportUris)
        {
            html.Append($"<li>{WebUtility.HtmlEncode(transportUri)}</li>");
        }

        html.Append("</ul>");

        var message = new SendMessage
        {
            Id = Guid.NewGuid(),
            Channel = pigeonOptions.Value.Channel,
            Sender = pigeonOptions.Value.Sender,
            Subject = $"[Transport Monitor] : {environment.ToUpperInvariant()} transports not empty",
            Content = html.ToString(),
            ContentType = "text/html"
        };

        foreach (var recipient in pigeonOptions.Value.Recipients)
        {
            message.AddRecipient(recipient, RecipientTypeTo);
        }

        await context.SendAsync(message, cancellationToken: cancellationToken);
    }
}
