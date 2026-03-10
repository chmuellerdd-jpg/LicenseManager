using System;
using System.Globalization;
using Licensing.Core.Fingerprinting;
using Licensing.Core.Keys;

namespace Licensing.Generator
{
    class Program
    {
        static int Main(string[] args)
        {
            Console.WriteLine("=== License Key Generator (Admin Tool) ===");
            Console.WriteLine();

            string machineId = null;
            string expiryStr = null;
            string secret = null;
            bool mockMode = false;

            // Parse command-line arguments
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "-m":
                    case "--machine-id":
                        if (i + 1 < args.Length) machineId = args[++i];
                        break;
                    case "-e":
                    case "--expiry":
                        if (i + 1 < args.Length) expiryStr = args[++i];
                        break;
                    case "-s":
                    case "--secret":
                        if (i + 1 < args.Length) secret = args[++i];
                        break;
                    case "--mock":
                        mockMode = true;
                        break;
                    case "-h":
                    case "--help":
                        PrintUsage();
                        return 0;
                }
            }

            // Interactive mode if arguments not provided
            if (string.IsNullOrWhiteSpace(secret))
            {
                Console.Write("Vendor Secret: ");
                secret = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(secret))
                {
                    Console.Error.WriteLine("Error: Vendor secret is required.");
                    return 1;
                }
            }

            if (string.IsNullOrWhiteSpace(machineId))
            {
                if (mockMode)
                {
                    var mockHw = new MockHardwareDataProvider();
                    var hwId = new HardwareIdentifier(mockHw);
                    machineId = hwId.GetMachineId();
                    Console.WriteLine($"[Mock Mode] Generated Machine ID: {machineId}");
                }
                else
                {
                    Console.Write("Machine ID (from customer): ");
                    machineId = Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(machineId))
                    {
                        Console.Error.WriteLine("Error: Machine ID is required.");
                        return 1;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(expiryStr))
            {
                Console.Write("Expiry Date (yyyy-MM-dd): ");
                expiryStr = Console.ReadLine();
            }

            if (!DateTime.TryParseExact(expiryStr, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTime expiryDate))
            {
                Console.Error.WriteLine($"Error: Invalid date format '{expiryStr}'. Expected yyyy-MM-dd.");
                return 1;
            }

            expiryDate = DateTime.SpecifyKind(expiryDate, DateTimeKind.Utc);

            try
            {
                var generator = new ProductKeyGenerator(secret);
                string productKey = generator.Generate(machineId, expiryDate);

                Console.WriteLine();
                Console.WriteLine("========================================");
                Console.WriteLine($"  Machine ID : {machineId}");
                Console.WriteLine($"  Expiry     : {expiryDate:yyyy-MM-dd}");
                Console.WriteLine($"  Product Key: {productKey}");
                Console.WriteLine("========================================");
                Console.WriteLine();

                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error generating key: {ex.Message}");
                return 1;
            }
        }

        static void PrintUsage()
        {
            Console.WriteLine("Usage: Licensing.Generator [options]");
            Console.WriteLine();
            Console.WriteLine("Options:");
            Console.WriteLine("  -m, --machine-id <id>    Customer's Machine ID");
            Console.WriteLine("  -e, --expiry <date>      Expiry date (yyyy-MM-dd)");
            Console.WriteLine("  -s, --secret <secret>    Vendor master secret");
            Console.WriteLine("  --mock                   Use mock hardware for testing");
            Console.WriteLine("  -h, --help               Show this help");
            Console.WriteLine();
            Console.WriteLine("If options are not provided, interactive mode is used.");
        }
    }
}
