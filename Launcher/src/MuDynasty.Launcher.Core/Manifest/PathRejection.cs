// <copyright file="PathRejection.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>Why a manifest path was rejected.</summary>
public enum PathRejection
{
    /// <summary>The path is valid.</summary>
    None,

    /// <summary>The path is null or empty.</summary>
    Empty,

    /// <summary>The path has more than 240 characters.</summary>
    TooLong,

    /// <summary>The path starts with '/', a drive letter or two backslashes.</summary>
    Absolute,

    /// <summary>The path contains a backslash.</summary>
    Backslash,

    /// <summary>The path has a "." or ".." segment.</summary>
    DotSegment,

    /// <summary>The path has an empty segment, like "a//b" or a trailing '/'.</summary>
    EmptySegment,

    /// <summary>
    /// The path has a control character, an invisible character (Unicode category Cf, such as the bidirectional
    /// overrides and the zero width characters, the Hangul fillers or the combining grapheme joiner), a space other
    /// than the plain one, a line or paragraph separator, one of &lt; &gt; " | ? * or ':' (alternate data streams).
    /// </summary>
    InvalidCharacter,

    /// <summary>A segment is a reserved device name, with or without extension, in any case.</summary>
    ReservedName,

    /// <summary>A segment ends with '.' or ' '.</summary>
    TrailingDotOrSpace,

    /// <summary>
    /// A segment has '~' followed by a digit, the form of a Windows 8.3 short name such as "MAIN~1.EXE", which
    /// could name the same file as another path of the manifest.
    /// </summary>
    ShortNameAlias,
}
