// <copyright file="FakeConsole.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Support;

/// <summary>A console which answers from a script and keeps everything printed.</summary>
internal sealed class FakeConsole : IPublisherConsole
{
    private readonly List<string> _prompts = [];

    /// <inheritdoc />
    public TextWriter Out { get; } = new StringWriter();

    /// <inheritdoc />
    public TextWriter Error => this.Out;

    /// <summary>Gets everything printed, including the prompts.</summary>
    public string Text => this.Out.ToString()!;

    /// <summary>Gets the questions asked.</summary>
    public IReadOnlyList<string> Prompts => this._prompts;

    /// <summary>Gets or sets the answer to a password question.</summary>
    public Func<string, string> Secret { get; set; } = _ => PublisherFixture.Password;

    /// <summary>Gets or sets the answer to a text question.</summary>
    public string? Line { get; set; }

    /// <inheritdoc />
    public char[] ReadSecret(string prompt)
    {
        this.Record(prompt);
        return this.Secret(prompt).ToCharArray();
    }

    /// <inheritdoc />
    public string? ReadLine(string prompt)
    {
        this.Record(prompt);
        return this.Line;
    }

    private void Record(string prompt)
    {
        this._prompts.Add(prompt);
        this.Out.WriteLine(prompt);
    }
}
