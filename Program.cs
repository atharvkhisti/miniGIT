using System;
using System.IO;

namespace MiniGit
{
    public class Program
    {
        public static void Main(string[] args)
        {
            // If no arguments are provided, show usage help
            if (args.Length == 0)
            {
                PrintUsage();
                return;
            }

            string command = args[0].ToLowerIgnoreCase();
            GitService gitService = new GitService();

            try
            {
                switch (command)
                {
                    case "init":
                        gitService.Init();
                        break;

                    case "add":
                        if (args.Length < 2)
                        {
                            Console.ForegroundColor = ConsoleColor.Red;
                            Console.WriteLine("Error: Filename argument is required.");
                            Console.ResetColor();
                            Console.WriteLine("Usage: minigit add <filename>");
                            return;
                        }
                        gitService.Add(args[1]);
                        break;

                    case "commit":
                        if (args.Length < 2 || string.IsNullOrWhiteSpace(args[1]))
                        {
                            Console.ForegroundColor = ConsoleColor.Red;
                            Console.WriteLine("Error: Commit message is required.");
                            Console.ResetColor();
                            Console.WriteLine("Usage: minigit commit \"<message>\"");
                            return;
                        }
                        gitService.Commit(args[1]);
                        break;

                    case "log":
                        gitService.Log();
                        break;

                    case "status":
                        gitService.Status();
                        break;

                    case "--help":
                    case "-h":
                        PrintUsage();
                        break;

                    default:
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"Error: Invalid command '{command}'.");
                        Console.ResetColor();
                        Console.WriteLine("Available commands: init, add, commit, log, status");
                        break;
                }
            }
            catch (FileNotFoundException ex)
            {
                PrintError("File Not Found", ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                PrintError("Invalid Operation", ex.Message);
            }
            catch (ArgumentException ex)
            {
                PrintError("Invalid Argument", ex.Message);
            }
            catch (IOException ex)
            {
                PrintError("I/O Error", ex.Message);
            }
            catch (Exception ex)
            {
                PrintError("Unexpected Error", ex.Message);
            }
        }

        /// <summary>
        /// Prints the usage guidelines for MiniGit.
        /// </summary>
        private static void PrintUsage()
        {
            Console.WriteLine("MiniGit - A simplified Git-like version control system.");
            Console.WriteLine();
            Console.WriteLine("Usage:");
            Console.WriteLine("  minigit init                Initialize a new empty repository");
            Console.WriteLine("  minigit add <filename>      Stage a file for next commit");
            Console.WriteLine("  minigit commit \"<message>\"  Commit staged files with a message");
            Console.WriteLine("  minigit log                 Show commit history");
            Console.WriteLine("  minigit status              Show staged and modified files");
            Console.WriteLine();
            Console.WriteLine("Options:");
            Console.WriteLine("  -h, --help                  Show help information");
        }

        /// <summary>
        /// Prints formatted error messages to the console.
        /// </summary>
        private static void PrintError(string type, string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write($"[{type}]: ");
            Console.ResetColor();
            Console.WriteLine(message);
        }
    }

    /// <summary>
    /// Extension helper for string comparisons in command parsing.
    /// </summary>
    public static class StringExtensions
    {
        public static string ToLowerIgnoreCase(this string val)
        {
            return val?.ToLowerInvariant() ?? string.Empty;
        }
    }
}
