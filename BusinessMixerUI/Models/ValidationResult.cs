using System.Collections.Generic;

namespace BusinessMixerUI;

public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; }
    public List<string> Warnings { get; set; }
    public Dictionary<string, int> Statistics { get; set; }

    public ValidationResult()
    {
        Errors = new List<string>();
        Warnings = new List<string>();
        Statistics = new Dictionary<string, int>();
    }

    /*public void Print()
    {
        Console.WriteLine("\n=== WYNIK WALIDACJI ===\n");
        
        if (IsValid)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✓ ROZWIĄZANIE POPRAWNE");
            Console.ResetColor();
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("✗ ROZWIĄZANIE NIEPOPRAWNE");
            Console.ResetColor();
        }

        if (Errors.Count > 0)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\nBŁĘDY ({Errors.Count}):");
            foreach (var error in Errors)
            {
                Console.WriteLine($"  ✗ {error}");
            }
            Console.ResetColor();
        }

        if (Warnings.Count > 0)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"\nOSTRZEŻENIA ({Warnings.Count}):");
            foreach (var warning in Warnings)
            {
                Console.WriteLine($"  ⚠ {warning}");
            }
            Console.ResetColor();
        }

        if (Statistics.Count > 0)
        {
            Console.WriteLine("\nSTATYSTYKI:");
            foreach (var stat in Statistics.OrderBy(s => s.Key))
            {
                Console.WriteLine($"  • {stat.Key}: {stat.Value}");
            }
        }
    }*/
}