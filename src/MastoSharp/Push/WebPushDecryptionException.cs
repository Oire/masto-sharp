namespace Oire.MastoSharp.Push;

/// <summary>
/// <see cref="WebPushDecryptor"/> could not read a push: its encoding is not one the library
/// knows, a header or the body is malformed or cut short, it was encrypted for other keys, or what
/// it holds is not a notification.
/// </summary>
/// <remarks>
/// Its message never contains a key, the auth secret or anything from the push.
/// </remarks>
public sealed class WebPushDecryptionException: MastodonException {
    /// <summary>Initializes the exception.</summary>
    /// <param name="message">What went wrong, in plain English for developers.</param>
    /// <param name="innerException">The exception that caused this one, or <see langword="null"/>.</param>
    public WebPushDecryptionException(string message, Exception? innerException = null) : base(message, innerException) { }
}
