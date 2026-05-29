using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace MiniGit
{
    /// <summary>
    /// Service that encapsulates the core business logic of MiniGit.
    /// Handles repo initialization, staging, committing, log, and status.
    /// </summary>
    public class GitService
    {
        // Define directory and file paths relative to the current working directory
        private readonly string repoDir = Path.Combine(Directory.GetCurrentDirectory(), ".minigit");
        private readonly string commitsDir;
        private readonly string objectsDir;
        private readonly string stagingDir;
        private readonly string headFilePath;
        private readonly string indexFilePath;

        public GitService()
        {
            commitsDir = Path.Combine(repoDir, "commits");
            objectsDir = Path.Combine(repoDir, "objects");
            stagingDir = Path.Combine(repoDir, "staging");
            headFilePath = Path.Combine(repoDir, "HEAD.txt");
            indexFilePath = Path.Combine(stagingDir, "index.txt");
        }

        /// <summary>
        /// INIT COMMAND: Initializes the .minigit folder structure.
        /// </summary>
        public void Init()
        {
            if (Directory.Exists(repoDir))
            {
                Console.WriteLine("Repository already initialized.");
                return;
            }

            try
            {
                // Create subfolders
                Directory.CreateDirectory(repoDir);
                Directory.CreateDirectory(commitsDir);
                Directory.CreateDirectory(objectsDir);
                Directory.CreateDirectory(stagingDir);

                // Create empty HEAD.txt and staging index.txt
                File.WriteAllText(headFilePath, string.Empty);
                File.WriteAllText(indexFilePath, string.Empty);

                Console.WriteLine("Repository initialized.");
            }
            catch (Exception ex)
            {
                throw new IOException($"Failed to initialize repository: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// ADD COMMAND: Stages a file for the next commit.
        /// </summary>
        /// <param name="filename">The relative path to the file to stage.</param>
        public void Add(string filename)
        {
            VerifyRepoInitialized();

            if (!File.Exists(filename))
            {
                throw new FileNotFoundException($"File not found: {filename}");
            }

            try
            {
                // 1. Read file content and generate SHA1 hash
                string content = File.ReadAllText(filename);
                string hash = HashHelper.GenerateHash(content);

                // 2. Store copy of file inside objects/ folder as <hash>.txt
                string objectPath = Path.Combine(objectsDir, $"{hash}.txt");
                File.WriteAllText(objectPath, content);

                // 3. Update the staging index (index.txt)
                // Read all current staged entries to avoid duplicates and update changed hashes
                var stagedEntries = ReadIndex();
                stagedEntries[filename] = hash;

                // Write the updated entries back to index.txt
                WriteIndex(stagedEntries);

                Console.WriteLine("File staged successfully.");
            }
            catch (Exception ex) when (!(ex is FileNotFoundException))
            {
                throw new IOException($"Failed to stage file '{filename}': {ex.Message}", ex);
            }
        }

        /// <summary>
        /// COMMIT COMMAND: Creates a snapshot of staged files.
        /// </summary>
        /// <param name="message">The commit message.</param>
        public void Commit(string message)
        {
            VerifyRepoInitialized();

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("Commit message cannot be empty.");
            }

            // 1. Read staged files from index.txt
            var stagedEntries = ReadIndex();
            if (stagedEntries.Count == 0)
            {
                throw new InvalidOperationException("No changes staged for commit. Stage files first using 'minigit add'.");
            }

            try
            {
                // 2. Create the Commit object
                var commit = new Commit
                {
                    Message = message,
                    Timestamp = DateTime.Now.ToString("yyyy-MM-dd hh:mm tt")
                };

                // Populate files in the commit
                foreach (var entry in stagedEntries)
                {
                    commit.Files.Add(new StagedFile
                    {
                        Name = entry.Key,
                        Hash = entry.Value
                    });
                }

                // 3. Generate Commit ID using SHA1(message + timestamp)
                commit.Id = HashHelper.GenerateHash(commit.Message + commit.Timestamp);

                // 4. Store commit as serialized JSON in commits/<commitid>.json
                string commitPath = Path.Combine(commitsDir, $"{commit.Id}.json");
                
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(commit, options);
                File.WriteAllText(commitPath, json);

                // 5. Update HEAD.txt with latest commit ID
                File.WriteAllText(headFilePath, commit.Id);

                // 6. Clear staging index
                File.WriteAllText(indexFilePath, string.Empty);

                Console.WriteLine("Commit created successfully.");
            }
            catch (Exception ex) when (!(ex is InvalidOperationException) && !(ex is ArgumentException))
            {
                throw new IOException($"Failed to create commit: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// LOG COMMAND: Displays commit history in reverse-chronological order.
        /// </summary>
        public void Log()
        {
            VerifyRepoInitialized();

            try
            {
                string[] commitFiles = Directory.GetFiles(commitsDir, "*.json");
                if (commitFiles.Length == 0)
                {
                    Console.WriteLine("No commits found.");
                    return;
                }

                var commits = new List<Commit>();
                foreach (var file in commitFiles)
                {
                    string json = File.ReadAllText(file);
                    var commit = JsonSerializer.Deserialize<Commit>(json);
                    if (commit != null)
                    {
                        commits.Add(commit);
                    }
                }

                // Sort commits by parsing their timestamps (reverse chronological order - newest first)
                commits.Sort((a, b) =>
                {
                    if (DateTime.TryParse(a.Timestamp, out DateTime dtA) && 
                        DateTime.TryParse(b.Timestamp, out DateTime dtB))
                    {
                        return dtB.CompareTo(dtA);
                    }
                    // Fallback to lexicographical comparison of timestamp if parsing fails
                    return string.Compare(b.Timestamp, a.Timestamp, StringComparison.Ordinal);
                });

                // Display commit details
                foreach (var commit in commits)
                {
                    Console.WriteLine($"Commit: {commit.Id}");
                    Console.WriteLine($"Message: {commit.Message}");
                    Console.WriteLine($"Time: {commit.Timestamp}");
                    Console.WriteLine();
                }
            }
            catch (Exception ex)
            {
                throw new IOException($"Failed to retrieve commit history: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// STATUS COMMAND: Shows staged files and modified files.
        /// </summary>
        public void Status()
        {
            VerifyRepoInitialized();

            try
            {
                // 1. Read staged files (index.txt)
                var stagedEntries = ReadIndex();

                // 2. Read committed files from the latest commit (HEAD.txt)
                var committedEntries = new Dictionary<string, string>();
                string headCommitId = File.ReadAllText(headFilePath).Trim();
                
                if (!string.IsNullOrEmpty(headCommitId))
                {
                    string commitPath = Path.Combine(commitsDir, $"{headCommitId}.json");
                    if (File.Exists(commitPath))
                    {
                        string json = File.ReadAllText(commitPath);
                        var commit = JsonSerializer.Deserialize<Commit>(json);
                        if (commit != null && commit.Files != null)
                        {
                            foreach (var file in commit.Files)
                            {
                                committedEntries[file.Name] = file.Hash;
                            }
                        }
                    }
                }

                // 3. Find modified files
                var modifiedFiles = new List<string>();

                // Gather all tracked files (either staged or committed)
                var allTrackedFiles = new HashSet<string>(stagedEntries.Keys);
                foreach (var file in committedEntries.Keys)
                {
                    allTrackedFiles.Add(file);
                }

                // Check for modifications
                foreach (var filename in allTrackedFiles)
                {
                    // Skip if the file was deleted in the workspace directory
                    if (!File.Exists(filename))
                    {
                        continue;
                    }

                    // Hash the current workspace file content
                    string currentContent = File.ReadAllText(filename);
                    string currentHash = HashHelper.GenerateHash(currentContent);

                    // Compare with staged hash if staged, or committed hash if not staged but committed
                    if (stagedEntries.TryGetValue(filename, out var stagedHash))
                    {
                        if (currentHash != stagedHash)
                        {
                            modifiedFiles.Add(filename);
                        }
                    }
                    else if (committedEntries.TryGetValue(filename, out var committedHash))
                    {
                        if (currentHash != committedHash)
                        {
                            modifiedFiles.Add(filename);
                        }
                    }
                }

                // 4. Output the results
                Console.WriteLine("Staged Files:");
                if (stagedEntries.Count > 0)
                {
                    foreach (var file in stagedEntries.Keys)
                    {
                        Console.WriteLine(file);
                    }
                }
                else
                {
                    Console.WriteLine("(none)");
                }

                Console.WriteLine();
                Console.WriteLine("Modified Files:");
                if (modifiedFiles.Count > 0)
                {
                    foreach (var file in modifiedFiles)
                    {
                        Console.WriteLine(file);
                    }
                }
                else
                {
                    Console.WriteLine("(none)");
                }
            }
            catch (Exception ex)
            {
                throw new IOException($"Failed to retrieve repository status: {ex.Message}", ex);
            }
        }

        #region Helper Methods

        /// <summary>
        /// Validates that the .minigit repository metadata directories and files exist.
        /// </summary>
        private void VerifyRepoInitialized()
        {
            bool isInitialized = Directory.Exists(repoDir) &&
                                 Directory.Exists(commitsDir) &&
                                 Directory.Exists(objectsDir) &&
                                 Directory.Exists(stagingDir) &&
                                 File.Exists(headFilePath) &&
                                 File.Exists(indexFilePath);

            if (!isInitialized)
            {
                throw new InvalidOperationException("Repository not initialized. Run 'minigit init' first.");
            }
        }

        /// <summary>
        /// Reads staging index file entries.
        /// </summary>
        /// <returns>A dictionary of filename -> hash mappings.</returns>
        private Dictionary<string, string> ReadIndex()
        {
            var entries = new Dictionary<string, string>();
            if (!File.Exists(indexFilePath)) return entries;

            string[] lines = File.ReadAllLines(indexFilePath);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                string[] parts = line.Split('|');
                if (parts.Length == 2)
                {
                    entries[parts[0]] = parts[1];
                }
            }
            return entries;
        }

        /// <summary>
        /// Writes staging entries back to the index file.
        /// </summary>
        /// <param name="entries">Staged filename -> hash entries dictionary.</param>
        private void WriteIndex(Dictionary<string, string> entries)
        {
            var lines = new List<string>();
            foreach (var entry in entries)
            {
                lines.Add($"{entry.Key}|{entry.Value}");
            }
            File.WriteAllLines(indexFilePath, lines);
        }

        #endregion
    }
}
