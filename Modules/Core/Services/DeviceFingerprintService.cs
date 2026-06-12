using System.Security.Cryptography;
using System.Text;

#if WINDOWS
using Microsoft.Win32;
using System.Management;
#endif

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class DeviceFingerprintService
    : IDeviceFingerprintService
{
    private readonly Lazy<string> _fingerprint;

    public DeviceFingerprintService()
    {
        _fingerprint = new Lazy<string>(
            CreateFingerprint,
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public string GetDeviceFingerprint()
    {
        return _fingerprint.Value;
    }

    private static string CreateFingerprint()
    {
        var components = GetHardwareComponents()
            .Select(NormalizeComponent)
            .Where(component => !string.IsNullOrWhiteSpace(component))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(component => component, StringComparer.Ordinal)
            .ToArray();

        if (components.Length == 0)
        {
            throw new InvalidOperationException(
                "No stable device identifiers are available.");
        }

        var payload = string.Join('|', components);
        var hash = SHA256.HashData(
            Encoding.UTF8.GetBytes(payload));

        return Convert.ToHexString(hash);
    }

    private static IEnumerable<string> GetHardwareComponents()
    {
#if WINDOWS
        foreach (var value in ReadWmiValues(
                     "SELECT UUID FROM Win32_ComputerSystemProduct",
                     "UUID"))
        {
            yield return $"SYSTEM:{value}";
        }

        foreach (var value in ReadWmiValues(
                     "SELECT SerialNumber FROM Win32_BaseBoard",
                     "SerialNumber"))
        {
            yield return $"BOARD:{value}";
        }

        foreach (var value in ReadWmiValues(
                     "SELECT ProcessorId FROM Win32_Processor",
                     "ProcessorId"))
        {
            yield return $"CPU:{value}";
        }

        var machineGuid = ReadMachineGuid();

        if (!string.IsNullOrWhiteSpace(machineGuid))
        {
            yield return $"MACHINE:{machineGuid}";
        }
#else
        yield return $"MACHINE:{Environment.MachineName}";
        yield return $"PLATFORM:{Environment.OSVersion.Platform}";
#endif
    }

#if WINDOWS
    private static IEnumerable<string> ReadWmiValues(
        string query,
        string propertyName)
    {
        var values = new List<string>();

        try
        {
            using var searcher = new ManagementObjectSearcher(query);
            using var results = searcher.Get();

            foreach (var managementObject in results
                         .OfType<ManagementObject>())
            {
                using (managementObject)
                {
                    var value = managementObject[propertyName]
                        ?.ToString();

                    if (IsUsableHardwareValue(value))
                    {
                        values.Add(value!);
                    }
                }
            }
        }
        catch (ManagementException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (PlatformNotSupportedException)
        {
        }

        return values;
    }

    private static string? ReadMachineGuid()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Cryptography",
                writable: false);
            var value = key?.GetValue("MachineGuid")?.ToString();
            return IsUsableHardwareValue(value)
                ? value
                : null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (System.Security.SecurityException)
        {
            return null;
        }
    }
#endif

    private static bool IsUsableHardwareValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var normalized = NormalizeComponent(value);

        return normalized.Length >= 4 &&
               normalized != "DEFAULTSTRING" &&
               normalized != "TOBEFILLEDBYOEM" &&
               normalized != "NONE" &&
               normalized != "UNKNOWN" &&
               normalized != "0000000000000000";
    }

    private static string NormalizeComponent(string value)
    {
        return new string(value
            .Trim()
            .ToUpperInvariant()
            .Where(char.IsLetterOrDigit)
            .ToArray());
    }
}
