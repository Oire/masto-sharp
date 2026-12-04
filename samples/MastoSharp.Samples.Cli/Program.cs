using Oire.MastoSharp;

// This sample is also the trimming and NativeAOT smoke test: CI publishes it both ways and runs
// the AOT build. Keep it free of reflection. Its output is plain lines, with no color and no
// progress animation, so it reads well with a screen reader.

Console.WriteLine($"MastoSharp {MastoSharpInfo.Version}");
Console.WriteLine($"User-Agent: {MastoSharpInfo.UserAgent}");
