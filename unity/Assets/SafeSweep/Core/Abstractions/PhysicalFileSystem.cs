using System;
using System.Collections.Generic;
using System.IO;

namespace SafeSweep.Core.Abstractions
{
    /// <summary>Real on-disk implementation rooted at a Unity project folder.</summary>
    public sealed class PhysicalFileSystem : IWritableFileSystem
    {
        private readonly string _root;

        public PhysicalFileSystem(string projectRoot)
        {
            if (string.IsNullOrEmpty(projectRoot)) throw new ArgumentNullException(nameof(projectRoot));
            _root = projectRoot.Replace('\\', '/').TrimEnd('/');
        }

        public string ProjectRoot { get { return _root; } }

        private string Abs(string relative)
        {
            return Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
        }

        public bool FileExists(string path) { return File.Exists(Abs(path)); }
        public bool DirectoryExists(string path) { return Directory.Exists(Abs(path)); }

        public IEnumerable<string> EnumerateFiles(string root)
        {
            string abs = Abs(root);
            if (!Directory.Exists(abs)) yield break;
            foreach (string f in Directory.EnumerateFiles(abs, "*", SearchOption.AllDirectories))
            {
                string rel = f.Replace('\\', '/');
                string prefix = _root + "/";
                if (rel.StartsWith(prefix, StringComparison.Ordinal)) rel = rel.Substring(prefix.Length);
                yield return rel;
            }
        }

        public string ReadAllText(string path) { return File.ReadAllText(Abs(path)); }
        public byte[] ReadAllBytes(string path) { return File.ReadAllBytes(Abs(path)); }
        public long GetFileSize(string path) { return new FileInfo(Abs(path)).Length; }

        public void CreateDirectory(string path) { Directory.CreateDirectory(Abs(path)); }

        public void WriteAllText(string path, string content)
        {
            string abs = Abs(path);
            string dir = Path.GetDirectoryName(abs);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(abs, content);
        }

        public void MoveFile(string from, string to)
        {
            string absTo = Abs(to);
            string dir = Path.GetDirectoryName(absTo);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.Move(Abs(from), absTo);
        }
    }
}
