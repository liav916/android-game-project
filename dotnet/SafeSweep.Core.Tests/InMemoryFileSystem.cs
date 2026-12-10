using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SafeSweep.Core.Abstractions;

namespace SafeSweep.Core.Tests
{
    /// <summary>An in-memory IFileSystem so audits can be exercised without touching disk.</summary>
    public sealed class InMemoryFileSystem : IWritableFileSystem
    {
        private readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _dirs = new(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyDictionary<string, byte[]> Files => _files;
        public List<string> MovedFrom { get; } = new();
        public List<string> MovedTo { get; } = new();

        public void AddFile(string path, string content) => AddFile(path, Encoding.UTF8.GetBytes(content));

        public void AddFile(string path, byte[] content)
        {
            path = Normalize(path);
            _files[path] = content;
            int slash = path.LastIndexOf('/');
            while (slash > 0)
            {
                string dir = path.Substring(0, slash);
                _dirs.Add(dir);
                slash = dir.LastIndexOf('/');
            }
        }

        public void AddDirectory(string path) => _dirs.Add(Normalize(path));

        private static string Normalize(string p) => p.Replace('\\', '/').TrimStart('/');

        public bool FileExists(string path) => _files.ContainsKey(Normalize(path));

        public bool DirectoryExists(string path) => _dirs.Contains(Normalize(path));

        public IEnumerable<string> EnumerateFiles(string root)
        {
            string prefix = Normalize(root).TrimEnd('/') + "/";
            return _files.Keys.Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).OrderBy(k => k).ToList();
        }

        public string ReadAllText(string path)
        {
            byte[] bytes = ReadAllBytes(path);
            return Encoding.UTF8.GetString(bytes);
        }

        public byte[] ReadAllBytes(string path)
        {
            if (!_files.TryGetValue(Normalize(path), out byte[] bytes))
                throw new System.IO.FileNotFoundException(path);
            return bytes;
        }

        public long GetFileSize(string path) => ReadAllBytes(path).Length;

        public void CreateDirectory(string path) => AddDirectory(path);

        public void WriteAllText(string path, string content) => AddFile(path, content);

        /// <summary>Total files present. Used to assert that nothing is ever deleted.</summary>
        public int FileCount => _files.Count;

        /// <summary>Mutates a quarantined file so hash verification can be tested.</summary>
        public void Corrupt(string path) => AddFile(path, "corrupted-content");

        public void MoveFile(string from, string to)
        {
            from = Normalize(from);
            to = Normalize(to);
            if (!_files.ContainsKey(from)) throw new System.IO.FileNotFoundException(from);
            if (_files.ContainsKey(to)) throw new System.IO.IOException("destination exists: " + to);

            _files[to] = _files[from];
            _files.Remove(from);
            MovedFrom.Add(from);
            MovedTo.Add(to);
            AddFile(to, _files[to]);
        }
    }
}
