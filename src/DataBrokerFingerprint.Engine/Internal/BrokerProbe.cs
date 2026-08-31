namespace DataBrokerFingerprint.Engine;

internal static class BrokerProbe
{
    public static bool ShouldFetch(BrokerDefinition broker) =>
        !broker.RequiresJavaScript
        && broker.Detection is DetectionMode.HttpGetSignals;

    public static async Task ProbeTemplateAsync(
        ScanContext context,
        BrokerDefinition broker,
        string template,
        QueryContext? extra,
        CancellationToken cancellationToken)
    {
        var uri = UrlExpander.TryExpand(template, context.Session.Subject, extra);
        if (uri is null)
            return;

        await ProbeUriAsync(context, broker, uri, cancellationToken).ConfigureAwait(false);
    }

    public static async Task ProbeUriAsync(
        ScanContext context,
        BrokerDefinition broker,
        Uri listingUri,
        CancellationToken cancellationToken)
    {
        context.NoteChecked();
        var subject = context.Session.Subject;

        if (!ShouldFetch(broker))
        {
            context.Add(FindingFactory.PossibleListing(broker, subject, listingUri));
            return;
        }

        ScanHttpResponse response;
        try
        {
            response = await context.Http.GetAsync(listingUri, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }

        if (response.Blocked)
            context.NoteBlocked();

        var finding = ListingDetector.TryCreate(subject, broker, listingUri, response);
        if (finding is not null)
            context.Add(finding);
    }
}
