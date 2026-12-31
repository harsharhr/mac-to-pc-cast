using System.Text;

namespace MacToPcCast.Core;

/// <summary>
/// Builds the UxPlay command line. Option names come from UxPlay's own
/// help text (print_info in uxplay.cpp), checked 2026-12-31:
///   -n name   network name of the AirPlay server
///   -nh       do not add "@hostname" after the name
/// </summary>
public static class EngineArguments
{
    /// <summary>DNS-SD service instance names are limited to 63 bytes of UTF-8.</summary>
    public const int MaxNameBytes = 63;

    public static IReadOnlyList<string> Build(AppSettings settings)
    {
        string name = NormalizeName(settings.PcName);
        string? problem = ValidateName(name);
        if (problem is not null)
        {
            throw new ArgumentException(problem, nameof(settings));
        }

        // Each item is passed as its own argument, so spaces in the name need no quoting.
        return ["-n", name, "-nh"];
    }

    public static string NormalizeName(string? name) => (name ?? string.Empty).Trim();

    /// <summary>Returns a plain-language problem, or null when the name is fine.</summary>
    public static string? ValidateName(string? name)
    {
        name = NormalizeName(name);
        if (name.Length == 0)
        {
            return "Give this PC a name, so you can pick it on your Mac.";
        }

        if (name.Any(char.IsControl))
        {
            return "The name can't contain line breaks or other control characters.";
        }

        if (name.StartsWith('-'))
        {
            return "The name can't start with a dash.";
        }

        if (Encoding.UTF8.GetByteCount(name) > MaxNameBytes)
        {
            return "The name is too long. Please shorten it.";
        }

        return null;
    }
}
