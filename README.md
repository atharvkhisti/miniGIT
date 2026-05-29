# MiniGit

**MiniGit** is a lightweight, command-line version control system built in C#. It mimics core Git concepts—repository initialization, file staging, commits, commit logs, and status tracking—in a simple, easy-to-understand, and modular structure.

This project is optimized for educational purposes and technical interviews. It avoids complex Git internals (like compression, diff engines, and branching) to keep the codebase clean and digestible (under ~400 lines of code).

---

## 🛠️ Setup Instructions

### 1. Install the .NET 8.0 SDK
Since the .NET SDK is not installed by default on your system, you can easily install it using the **Windows Package Manager** (`winget`).

Open your command prompt or PowerShell and run:
```bash
winget install Microsoft.DotNet.SDK.8
```

> [!IMPORTANT]
> **After installation completes, please restart your command prompt or terminal window** so that the `dotnet` command is recognized in your environment.

### 2. Build the Project
Navigate to the directory where MiniGit is stored and build it using the .NET CLI:
```bash
cd "c:\Users\Atharv Khisti\Desktop\MiniGit"
dotnet build
```

---

## 🚀 How to Run & Sample Usage

You can execute MiniGit using the standard `dotnet run` syntax. Here is a step-by-step example workflow:

### Step 1: Initialize the Repository
Initialize the metadata directory and staging files:
```bash
dotnet run -- init
```
**Expected Output:**
```
Repository initialized.
```

### Step 2: Create and Stage Files
Create a file (e.g. `notes.txt`) and add some content:
```bash
echo "Hello, MiniGit!" > notes.txt
```

Stage the file:
```bash
dotnet run -- add notes.txt
```
**Expected Output:**
```
File staged successfully.
```

### Step 3: Check Repository Status
Check what files are staged or modified:
```bash
dotnet run -- status
```
**Expected Output:**
```
Staged Files:
notes.txt

Modified Files:
(none)
```

Now, modify the content of `notes.txt`:
```bash
echo "Hello, MiniGit! Updated version." > notes.txt
```

Run `status` again to see it in the modified section:
```bash
dotnet run -- status
```
**Expected Output:**
```
Staged Files:
notes.txt

Modified Files:
notes.txt
```

### Step 4: Create a Commit
Commit your staged file with a message:
```bash
dotnet run -- commit "Initial commit of notes"
```
**Expected Output:**
```
Commit created successfully.
```

### Step 5: View the Commit History
Display the list of commits in reverse-chronological order:
```bash
dotnet run -- log
```
**Expected Output:**
```
Commit: 8f9b9f71c4c810f135b1c5c0839e5e78696abfa1
Message: Initial commit of notes
Time: 2026-05-29 08:35 PM
```

---

## 🏗️ How it Works Internally

MiniGit uses a local metadata folder called `.minigit/` to track repository states, which is structured as follows:

```
.minigit/
├── staging/
│     └── index.txt   <-- Holds lists of staged files and their hashes (Format: filename|hash)
├── commits/
│     └── <id>.json   <-- Holds JSON commit snapshots (Id, Message, Timestamp, Files)
├── objects/
│     └── <hash>.txt  <-- Stores a copy of staged file contents named after their SHA1 hash
└── HEAD.txt          <-- Points to the latest commit ID
```

### Flow of Execution

1. **`init`**: Creates the `.minigit/` directory structure.
2. **`add <filename>`**: 
   - Reads the file, hashes its content using **SHA1**.
   - Writes a backup of the content to `.minigit/objects/<hash>.txt` (similar to Git's blob storage).
   - Maps the filename to its content hash in `.minigit/staging/index.txt`.
3. **`commit "<message>"`**:
   - Reads `.minigit/staging/index.txt` to gather all staged files and hashes.
   - Saves a serialized JSON representing the `Commit` state to `.minigit/commits/<commit_id>.json`.
   - Writes the new commit ID to `HEAD.txt`.
   - Clears the staging `index.txt` for the next set of changes.
4. **`status`**:
   - Shows currently staged files from `index.txt`.
   - Re-hashes files in the workspace and compares them to the hashes in the staging index or the latest commit (from `HEAD.txt`) to identify modified files.

---

## 🤝 Relation to Real Git Concepts

MiniGit is a simplified abstraction of real Git internals:

| Concept | MiniGit | Real Git |
| :--- | :--- | :--- |
| **Object Database** | Saved as plain text files in `.minigit/objects/<hash>.txt`. | Compressed using zlib and sorted in `.git/objects/` under folders corresponding to the first two hash characters. |
| **Staging Area** | A simple text file `.minigit/staging/index.txt` listing `filename\|hash`. | A binary file `.git/index` that caches file paths, modification dates, and object hashes. |
| **Commits** | Serialized as human-readable `.json` metadata files in `.minigit/commits/`. | Stored as Git objects of type `commit` containing author metadata, tree hashes, and parent hashes. |
| **HEAD pointer** | Stored in `HEAD.txt` containing the latest commit hash. | A pointer file `.git/HEAD` referencing the active branch (e.g., `ref: refs/heads/main`). |
| **Hashing** | Simple C# `SHA1` utility. | Uses `SHA-1` (or modern `SHA-256`) of header content (object type + size) + file contents. |
