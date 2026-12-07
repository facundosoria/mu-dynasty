// <copyright file="SystemPublisherConsole.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher;

/// <summary>The console of the process. A redirected input is read line by line.</summary>
internal sealed class SystemPublisherConsole : IPublisherConsole
{
    private const int MaxSecretLength = 1024;

    /// <inheritdoc />
    public TextWriter Out => Console.Out;

    /// <inheritdoc />
    public TextWriter Error => Console.Error;

    /// <inheritdoc />
    public char[] ReadSecret(string prompt)
    {
        Console.Error.Write(prompt + ": ");
        if (Console.IsInputRedirected)
        {
            var line = Console.In.ReadLine() ?? throw PublisherException.Usage("The input ended before the password.");
            Console.Error.WriteLine();

            // Some shells put a byte order mark in front of what they pipe.
            return line.TrimStart((char)0xFEFF).ToCharArray();
        }

        var buffer = new char[MaxSecretLength];
        var length = 0;
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                break;
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                length = Math.Max(0, length - 1);
            }
            else if (!char.IsControl(key.KeyChar) && length < buffer.Length)
            {
                buffer[length++] = key.KeyChar;
            }
        }

        Console.Error.WriteLine();
        var secret = buffer[..length];
        Array.Clear(buffer);
        return secret;
    }

    /// <inheritdoc />
    public string? ReadLine(string prompt)
    {
        Console.Error.Write(prompt + ": ");
        return Console.In.ReadLine();
    }
}
