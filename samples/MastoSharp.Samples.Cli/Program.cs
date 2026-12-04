using Oire.MastoSharp;
using Oire.MastoSharp.Samples.Cli;

// This sample is also the trimming and NativeAOT smoke test: CI publishes it both ways and runs
// the AOT build with --self-test. Keep it free of reflection. Its output is plain lines, with no
// color and no progress animation, so it reads well with a screen reader.

using var stop = new CancellationTokenSource();

Console.CancelKeyPress += (_, eventArgs) => {
    // Ctrl+C ends the command cleanly instead of killing the process.
    eventArgs.Cancel = true;
    stop.Cancel();
};

try {
    return args switch {
        ["--self-test"] => await SelfTest.RunAsync(),
        ["detect", var address] => await SampleCommands.DetectAsync(address, stop.Token),
        ["signin", var address] => await SampleCommands.SignInAsync(address, outOfBand: false, stop.Token),
        ["signin", var address, "--oob"] => await SampleCommands.SignInAsync(address, outOfBand: true, stop.Token),
        ["home", var address, var token] => await SampleCommands.HomeAsync(address, token, stop.Token),
        ["thread", var address, var token, var statusId] =>
            await SampleCommands.ThreadAsync(address, token, statusId, stop.Token),
        ["stream", var address, var token] => await SampleCommands.StreamAsync(address, token, stop.Token),
        [] or ["--help"] or ["-h"] or ["help"] => PrintUsage(Console.Out, 0),
        _ => PrintUsage(Console.Error, 2),
    };
} catch (OperationCanceledException) when (stop.IsCancellationRequested) {
    Console.WriteLine("Stopped.");

    return 0;
} catch (MastodonException exception) {
    Console.Error.WriteLine($"Error: {exception.Message}");

    return 1;
} catch (ArgumentException exception) {
    Console.Error.WriteLine($"Error: {exception.Message}");

    return 2;
}

static int PrintUsage(TextWriter writer, int exitCode) {
    writer.WriteLine($"MastoSharp sample, library version {MastoSharpInfo.Version}");
    writer.WriteLine("Usage:");
    writer.WriteLine("  detect <address>                         Detects the server and prints what it is.");
    writer.WriteLine("  signin <address> [--oob]                 Signs in and prints the access token.");
    writer.WriteLine("  home <address> <token>                   Prints the newest 20 posts of the home timeline.");
    writer.WriteLine("  thread <address> <token> <status id>     Prints a post with its ancestors and replies.");
    writer.WriteLine("  stream <address> <token>                 Prints the user stream until Ctrl+C.");
    writer.WriteLine("  --self-test                              Parses embedded JSON and exits, with no server.");
    writer.WriteLine("The address is a domain, a URL or a handle, such as @alice@example.com.");

    return exitCode;
}
