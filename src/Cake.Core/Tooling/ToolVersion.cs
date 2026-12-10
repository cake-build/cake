// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace Cake.Core.Tooling;

/// <summary>
/// Represents a tool version used by <see cref="ToolSettings.MinToolVersion"/>
/// to select version-specific command-line syntax.
/// </summary>
/// <remarks>
/// Comparison uses major, minor, patch, then ordinal ignore-case pre-release strings
/// (not SemVer identifier order, so <c>beta.10</c> is less than <c>beta.2</c>).
/// Build metadata is ignored for precedence (SemVer §10) but included in equality.
/// </remarks>
public sealed partial class ToolVersion :
    IComparable,
    IComparable<ToolVersion>,
    IEquatable<ToolVersion>,
    IComparisonOperators<ToolVersion, ToolVersion, bool>,
    IParsable<ToolVersion>
{
    /// <summary>
    /// Gets the default version of a tool version.
    /// </summary>
    public static ToolVersion Zero { get; } = new ToolVersion(0, 0, 0, null, null, "0.0.0");

    [GeneratedRegex(
        @"^(?<Major>0|(?:[1-9]\d*))(?:\.(?<Minor>0|(?:[1-9]\d*))(?:\.(?<Patch>0|(?:[1-9]\d*)))?)?(?:\-(?<PreRelease>[0-9A-Z\.-]+))?(?:\+(?<Meta>[0-9A-Z\.-]+))?$",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.IgnoreCase)]
    private static partial Regex VersionRegex();

    /// <summary>
    /// Gets the major number of the version.
    /// </summary>
    public int Major { get; }

    /// <summary>
    /// Gets the minor number of the version.
    /// </summary>
    public int Minor { get; }

    /// <summary>
    /// Gets the patch number of the version.
    /// </summary>
    public int Patch { get; }

    /// <summary>
    /// Gets the prerelease of the version.
    /// </summary>
    public string PreRelease { get; }

    /// <summary>
    /// Gets the meta of the version.
    /// </summary>
    public string Meta { get; }

    /// <summary>
    /// Gets a value indicating whether the version is a prerelease or not.
    /// </summary>
    public bool IsPreRelease { get; }

    /// <summary>
    /// Gets a value indicating whether the version has meta or not.
    /// </summary>
    public bool HasMeta { get; }

    /// <summary>
    /// Gets the version string of the tool version.
    /// </summary>
    public string VersionString { get; }

    /// <summary>
    /// Gets the assembly version of the tool version.
    /// </summary>
    public Version AssemblyVersion { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ToolVersion"/> class.
    /// </summary>
    /// <param name="major">Major number.</param>
    /// <param name="minor">Minor number.</param>
    /// <param name="patch">Patch number.</param>
    /// <param name="preRelease">Prerelease string.</param>
    /// <param name="meta">Meta string.</param>
    /// <param name="versionString">The complete version number.</param>
    public ToolVersion(int major, int minor = 0, int patch = 0, string preRelease = null, string meta = null, string versionString = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(major);
        ArgumentOutOfRangeException.ThrowIfNegative(minor);
        ArgumentOutOfRangeException.ThrowIfNegative(patch);

        Major = major;
        Minor = minor;
        Patch = patch;
        AssemblyVersion = new Version(major, minor, patch);
        IsPreRelease = !string.IsNullOrEmpty(preRelease);
        HasMeta = !string.IsNullOrEmpty(meta);
        PreRelease = IsPreRelease ? preRelease : null;
        Meta = HasMeta ? meta : null;

        if (!string.IsNullOrEmpty(versionString))
        {
            VersionString = versionString;
        }
        else
        {
            var sb = new StringBuilder();
            sb.AppendFormat(CultureInfo.InvariantCulture, "{0}.{1}.{2}", Major, Minor, Patch);

            if (IsPreRelease)
            {
                sb.AppendFormat(CultureInfo.InvariantCulture, "-{0}", PreRelease);
            }

            if (HasMeta)
            {
                sb.AppendFormat(CultureInfo.InvariantCulture, "+{0}", Meta);
            }

            VersionString = sb.ToString();
        }
    }

    /// <summary>
    /// Creates a <see cref="ToolVersion"/> from generic integer parts.
    /// </summary>
    /// <typeparam name="T">The integer type of the version parts.</typeparam>
    /// <param name="major">Major number.</param>
    /// <param name="minor">Minor number.</param>
    /// <param name="patch">Patch number.</param>
    /// <returns>The created tool version.</returns>
    [CLSCompliant(false)]
    public static ToolVersion Create<T>(T major, T minor = default, T patch = default)
        where T : IBinaryInteger<T>
    {
        return new ToolVersion(
            ToNonNegativeInt(major, nameof(major)),
            ToNonNegativeInt(minor, nameof(minor)),
            ToNonNegativeInt(patch, nameof(patch)));
    }

    /// <inheritdoc />
    public static ToolVersion Parse(string s, IFormatProvider provider)
    {
        if (TryParse(s, provider, out var result))
        {
            return result;
        }

        throw new FormatException($"The input string '{s}' was not in a correct tool version format.");
    }

    /// <inheritdoc />
    public static bool TryParse([NotNullWhen(true)] string s, IFormatProvider provider, [MaybeNullWhen(false)] out ToolVersion result)
    {
        result = null;

        if (string.IsNullOrEmpty(s))
        {
            return false;
        }

        var match = VersionRegex().Match(s);
        if (!match.Success)
        {
            return false;
        }

        if (!int.TryParse(
                match.Groups["Major"].Value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var major))
        {
            return false;
        }

        var minor = 0;
        if (match.Groups["Minor"].Success &&
            !int.TryParse(
                match.Groups["Minor"].Value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out minor))
        {
            return false;
        }

        var patch = 0;
        if (match.Groups["Patch"].Success &&
            !int.TryParse(
                match.Groups["Patch"].Value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out patch))
        {
            return false;
        }

        result = new ToolVersion(
            major,
            minor,
            patch,
            match.Groups["PreRelease"].Success ? match.Groups["PreRelease"].Value : null,
            match.Groups["Meta"].Success ? match.Groups["Meta"].Value : null,
            s);

        return true;
    }

    /// <summary>
    /// Checks if two <see cref="ToolVersion"/> objects are equal.
    /// </summary>
    /// <param name="other">The other tool version to test equality to.</param>
    /// <returns>A boolean indicating whether the objects were equal or not.</returns>
    public bool Equals(ToolVersion other)
    {
        return other is object
               && Major == other.Major
               && Minor == other.Minor
               && Patch == other.Patch
               && string.Equals(PreRelease, other.PreRelease, StringComparison.OrdinalIgnoreCase)
               && string.Equals(Meta, other.Meta, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Compares this instance to another <see cref="ToolVersion"/>.
    /// </summary>
    /// <param name="other">The tool version object to compare with.</param>
    /// <returns>Return 0 if the objects are identical, 1 if this version is newer and -1 if this version is older.</returns>
    /// <remarks>
    /// Pre-release identifiers are compared as ordinal ignore-case strings, not as SemVer identifiers.
    /// Build metadata is ignored.
    /// </remarks>
    public int CompareTo(ToolVersion other)
    {
        if (other is null)
        {
            return 1;
        }

        var major = Major.CompareTo(other.Major);
        if (major != 0)
        {
            return major;
        }

        var minor = Minor.CompareTo(other.Minor);
        if (minor != 0)
        {
            return minor;
        }

        var patch = Patch.CompareTo(other.Patch);
        if (patch != 0)
        {
            return patch;
        }

        if (IsPreRelease != other.IsPreRelease)
        {
            return other.IsPreRelease ? 1 : -1;
        }

        return Math.Sign(StringComparer.OrdinalIgnoreCase.Compare(PreRelease, other.PreRelease));
    }

    /// <summary>
    /// Compares this instance to another object.
    /// </summary>
    /// <param name="obj">The object we compare with.</param>
    /// <returns>Return 0 if the objects are identical, 1 if the version is newer and -1 if the version is older.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="obj"/> is not a <see cref="ToolVersion"/>.</exception>
    public int CompareTo(object obj)
    {
        if (obj is null)
        {
            return 1;
        }

        if (obj is ToolVersion toolVersion)
        {
            return CompareTo(toolVersion);
        }

        throw new ArgumentException("Object must be of type ToolVersion.", nameof(obj));
    }

    /// <inheritdoc />
    public override bool Equals(object obj)
    {
        return obj is ToolVersion toolVersion
               && Equals(toolVersion);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            var hashCode = Major;
            hashCode = (hashCode * 397) ^ Minor;
            hashCode = (hashCode * 397) ^ Patch;
            hashCode = (hashCode * 397) ^ (PreRelease != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(PreRelease) : 0);
            hashCode = (hashCode * 397) ^ (Meta != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Meta) : 0);
            return hashCode;
        }
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return VersionString;
    }

    /// <summary>
    /// Converts an integer major version to a <see cref="ToolVersion"/>.
    /// </summary>
    /// <param name="major">The major version.</param>
    public static implicit operator ToolVersion(int major) => new ToolVersion(major);

    /// <summary>
    /// Converts a decimal major.minor version to a <see cref="ToolVersion"/>.
    /// Trailing zeros in the fractional part are preserved through decimal scale.
    /// </summary>
    /// <param name="majorMinor">The major.minor version.</param>
    public static implicit operator ToolVersion(decimal majorMinor)
    {
        if (majorMinor < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(majorMinor), "Tool version parts cannot be negative.");
        }

        var scale = (byte)((decimal.GetBits(majorMinor)[3] >> 16) & 0x7F);
        var integer = decimal.Truncate(majorMinor);
        var major = decimal.ToInt32(integer);
        if (scale == 0)
        {
            return new ToolVersion(major);
        }

        var scaledMinor = (majorMinor - integer) * (decimal)Math.Pow(10, scale);
        var minor = decimal.ToInt32(decimal.Round(scaledMinor, 0, MidpointRounding.AwayFromZero));

        return new ToolVersion(major, minor);
    }

    /// <summary>
    /// Converts an array of version parts to a <see cref="ToolVersion"/>.
    /// </summary>
    /// <param name="versionParts">The version parts (0-3 non-negative integers).</param>
    public static implicit operator ToolVersion(int[] versionParts)
    {
        if (versionParts is null)
        {
            return null;
        }

        return versionParts.Length switch
        {
            0 => Zero,
            1 => new ToolVersion(versionParts[0]),
            2 => new ToolVersion(versionParts[0], versionParts[1]),
            3 => new ToolVersion(versionParts[0], versionParts[1], versionParts[2]),
            _ => throw new ArgumentException("Tool version arrays can contain at most three parts (major, minor, patch).", nameof(versionParts))
        };
    }

    /// <summary>
    /// Converts a major/minor tuple to a <see cref="ToolVersion"/>.
    /// </summary>
    /// <param name="version">The major and minor version parts.</param>
    public static implicit operator ToolVersion((int Major, int Minor) version) => new ToolVersion(version.Major, version.Minor);

    /// <summary>
    /// Converts a major/minor/patch tuple to a <see cref="ToolVersion"/>.
    /// </summary>
    /// <param name="version">The major, minor and patch version parts.</param>
    public static implicit operator ToolVersion((int Major, int Minor, int Patch) version) => new ToolVersion(version.Major, version.Minor, version.Patch);

    /// <summary>
    /// Converts a <see cref="Version"/> to a <see cref="ToolVersion"/>.
    /// </summary>
    /// <param name="version">The version.</param>
    public static implicit operator ToolVersion(Version version)
    {
        if (version is null)
        {
            return null;
        }

        return new ToolVersion(version.Major, Math.Max(0, version.Minor), Math.Max(0, version.Build));
    }

    /// <summary>
    /// Converts a version string to a <see cref="ToolVersion"/>.
    /// </summary>
    /// <param name="version">The version string.</param>
    /// <exception cref="FormatException">Thrown when <paramref name="version"/> is not a valid tool version.</exception>
    public static implicit operator ToolVersion(string version)
    {
        if (version is null)
        {
            return null;
        }

        return Parse(version, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The greater than-operator for the <see cref="ToolVersion"/> class.
    /// </summary>
    /// <param name="left">First tool version.</param>
    /// <param name="right">Second tool version.</param>
    /// <returns>A value indicating if the left operand was greater than the right operand.</returns>
    public static bool operator >(ToolVersion left, ToolVersion right)
        => left is { } && left.CompareTo(right) > 0;

    /// <summary>
    /// The less than-operator for the <see cref="ToolVersion"/> class.
    /// </summary>
    /// <param name="left">First tool version.</param>
    /// <param name="right">Second tool version.</param>
    /// <returns>A value indicating if the left operand was less than the right operand.</returns>
    public static bool operator <(ToolVersion left, ToolVersion right)
        => left is { }
            ? left.CompareTo(right) < 0
            : right is { };

    /// <summary>
    /// The greater than or equal to-operator for the <see cref="ToolVersion"/> class.
    /// </summary>
    /// <param name="left">First tool version.</param>
    /// <param name="right">Second tool version.</param>
    /// <returns>A value indicating if the left operand was greater than or equal to the right operand.</returns>
    public static bool operator >=(ToolVersion left, ToolVersion right)
        => left is { }
            ? left.CompareTo(right) >= 0
            : right is null;

    /// <summary>
    /// The lesser than or equal to-operator for the <see cref="ToolVersion"/> class.
    /// </summary>
    /// <param name="left">First tool version.</param>
    /// <param name="right">Second tool version.</param>
    /// <returns>A value indicating if the left operand was lesser than or equal to the right operand.</returns>
    public static bool operator <=(ToolVersion left, ToolVersion right)
        => left is null || left.CompareTo(right) <= 0;

    /// <summary>
    /// The equal to-operator for the <see cref="ToolVersion"/> class.
    /// </summary>
    /// <param name="left">First tool version.</param>
    /// <param name="right">Second tool version.</param>
    /// <returns>A value indicating if the left operand was equal to the right operand.</returns>
    public static bool operator ==(ToolVersion left, ToolVersion right)
        => left?.Equals(right) ?? right is null;

    /// <summary>
    /// The not equal to-operator for the <see cref="ToolVersion"/> class.
    /// </summary>
    /// <param name="left">First tool version.</param>
    /// <param name="right">Second tool version.</param>
    /// <returns>A value indicating if the left operand was not equal to the right operand.</returns>
    public static bool operator !=(ToolVersion left, ToolVersion right)
        => !(left?.Equals(right) ?? right is null);

    private static int ToNonNegativeInt<T>(T value, string paramName)
        where T : IBinaryInteger<T>
    {
        int converted;
        try
        {
            converted = int.CreateChecked(value);
        }
        catch (OverflowException overflowException)
        {
            throw new ArgumentOutOfRangeException(paramName, overflowException.Message);
        }

        ArgumentOutOfRangeException.ThrowIfNegative(converted, paramName);
        return converted;
    }
}
