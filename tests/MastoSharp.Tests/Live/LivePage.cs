using System.Net;

namespace Oire.MastoSharp.Tests.Live;

/// <summary>
/// A page <see cref="LiveSignIn"/> reached: where it ended up, its status and HTML, and every
/// address on the way there, redirects included (empty HTML for the out-of-band redirect itself).
/// </summary>
public sealed record LivePage(Uri Uri, HttpStatusCode Status, string Html, IReadOnlyList<Uri> Visited);
