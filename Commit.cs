using System;
using System.Collections.Generic;

namespace MiniGit
{
    /// <summary>
    /// Represents a MiniGit commit object which will be serialized to JSON.
    /// </summary>
    public class Commit
    {
        public string Id { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Timestamp { get; set; } = string.Empty;
        
        // List of files tracked by this commit
        public List<StagedFile> Files { get; set; } = new List<StagedFile>();
    }

    /// <summary>
    /// Represents a file tracked by a commit, associating its name with its content hash.
    /// </summary>
    public class StagedFile
    {
        public string Name { get; set; } = string.Empty;
        public string Hash { get; set; } = string.Empty;
    }
}
