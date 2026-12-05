using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Servers;

/// <summary>
/// A host-meta document (RFC 6415), of which detection reads the <c>lrdd</c> template: the
/// WebFinger address of a split-domain server, on the host that serves the API. Servers answer it
/// in XML, or in JSON when asked for JSON.
/// </summary>
internal sealed record HostMeta {
    private const string LrddRel = "lrdd";
    private static readonly XNamespace Xrd = "http://docs.oasis-open.org/ns/xri/xrd-1.0";

    /// <summary>Gets the <c>lrdd</c> template, or null when the document has none.</summary>
    public string? LrddTemplate { get; init; }

    /// <summary>Reads a host-meta document, XML or JSON; null when it is neither.</summary>
    public static HostMeta? Parse(string text) {
        var trimmed = text.TrimStart();

        try {
            if (trimmed.StartsWith('{')) {
                var links = JsonSerializer.Deserialize(trimmed, InternalJsonContext.Default.WebFingerResult)?.Links
                    ?? [];
                var lrdd = links.FirstOrDefault(link => link.Rel == LrddRel && link.Template is not null);

                return new HostMeta { LrddTemplate = lrdd?.Template };
            }

            var document = XDocument.Parse(trimmed);
            var template = document.Root?
                .Elements()
                .Where(element => element.Name == Xrd + "Link" || element.Name.LocalName == "Link")
                .FirstOrDefault(element => (string?)element.Attribute("rel") == LrddRel)?
                .Attribute("template")?.Value;

            return new HostMeta { LrddTemplate = template };
        } catch (JsonException) {
            return null;
        } catch (XmlException) {
            return null;
        }
    }
}
