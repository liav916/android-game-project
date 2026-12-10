using System.Collections.Generic;

namespace SafeSweep.Core.Abstractions
{
    /// <summary>
    /// All file access in SafeSweep goes through this interface so that the
    /// engine can be exercised against an in-memory project in unit tests.
    /// Paths are always project-relative and use '/' as the separator.
    /// </summary>
    public interface IFileSystem
    {
        bool FileExists(string path);
        bool DirectoryExists(string path);

        /// <summary>Enumerates every file under <paramref name="root"/>, recursively, as project-relative '/' paths.</summary>
        IEnumerable<string> EnumerateFiles(string root);

        string ReadAllText(string path);
        byte[] ReadAllBytes(string path);
        long GetFileSize(string path);

        void CreateDirectory(string path);
        void MoveFile(string from, string to);
    }
}

namespace SafeSweep.Core.Abstractions
{
    /// <summary>
    /// Writing is a separate capability from reading and moving: an audit needs only
    /// the latter, so the read-only path cannot accidentally write.
    /// </summary>
    public interface IWritableFileSystem : IFileSystem
    {
        void WriteAllText(string path, string content);
    }
}
