using System;
using TmsApi.Infrastructure.Services;

public class TestCrypto
{
    public static void Main()
    {
        var service = new CrytoDemoService();

        string hash1 = service.HashUserPassword("Password123!");
        string hash2 = service.HashUserPassword("Password123!");

        Console.WriteLine($"Hash 1: {hash1}");
        Console.WriteLine($"Hash 2: {hash2}");

        bool match1 = service.VerifyUserPassword("Password123!", hash1);
        bool match2 = service.VerifyUserPassword("Password123!", hash2);

        Console.WriteLine($"Match 1 Valid: {match1}");
        Console.WriteLine($"Match 2 Valid: {match2}");
    }
}