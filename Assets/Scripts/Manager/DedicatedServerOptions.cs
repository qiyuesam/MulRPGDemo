using System;
using System.Net;
using System.Net.Sockets;

internal sealed class DedicatedServerOptions
{
    public string ListenAddress { get; private set; } = "127.0.0.1";
    public int Port { get; private set; }
    public int TestWeaponId { get; private set; }
    public bool TraceAttacks { get; private set; }

    public static bool ShouldStart(string[] args)
    {
#if UNITY_SERVER && !UNITY_EDITOR
        return true;
#else
        return Array.IndexOf(args, "-server") >= 0;
#endif
    }

    public static DedicatedServerOptions Parse(string[] args, int defaultPort)
    {
        var options = new DedicatedServerOptions { Port = defaultPort };
        for (int index = 1; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "-bind":
                    string address = ReadValue(args, ref index);
                    if (!IPAddress.TryParse(address, out IPAddress ip) ||
                        ip.AddressFamily != AddressFamily.InterNetwork)
                        throw new ArgumentException("-bind requires an IPv4 address.");
                    options.ListenAddress = ip.ToString();
                    break;
                case "-port":
                    options.Port = ReadNumber(args, ref index, 65535);
                    break;
                case "-test-weapon-id":
                    options.TestWeaponId = ReadNumber(args, ref index, int.MaxValue);
                    break;
                case "-trace-attacks":
                    options.TraceAttacks = true;
                    break;
            }
        }
        return options;
    }

    private static int ReadNumber(string[] args, ref int index, int max)
    {
        string flag = args[index];
        string value = ReadValue(args, ref index);
        if (!int.TryParse(value, out int number) || number < 1 || number > max)
            throw new ArgumentException($"{flag} requires an integer from 1 to {max}.");
        return number;
    }

    private static string ReadValue(string[] args, ref int index)
    {
        string flag = args[index++];
        if (index >= args.Length || args[index].StartsWith("-", StringComparison.Ordinal))
            throw new ArgumentException($"{flag} requires a value.");
        return args[index];
    }
}
