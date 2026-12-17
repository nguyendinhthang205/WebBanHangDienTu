using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.Hosting;

namespace WebBanHangDienTu.Services
{
    /// <summary>
    /// Quản lý tập trung kho tệp XML trong App_Data/xml, lược đồ XSD (Schemas), mẫu XSLT (Templates)
    /// và thư mục kết xuất công khai wwwroot/exports.
    /// Đảm bảo an toàn XXE (DtdProcessing.Prohibit, XmlResolver = null), khóa đọc/ghi đồng bộ (SyncRoot)
    /// và thay thế tệp nguyên tử (Atomic File.Replace không tạo khoảng trống mất tệp).
    /// </summary>
    public class XmlStore
    {
        public string ContentRoot { get; }
        public string SeedDir { get; }
        public string DataDir { get; }
        public string SyncDir { get; }
        public string SchemaDir { get; }
        public string TemplateDir { get; }
        public string ExportDir { get; }

        public object SyncRoot { get; } = new object();

        public XmlStore(IWebHostEnvironment env)
        {
            ContentRoot = env.ContentRootPath;
            SeedDir = Path.Combine(ContentRoot, "Seed");
            DataDir = Path.Combine(ContentRoot, "App_Data", "xml");
            SyncDir = Path.Combine(ContentRoot, "App_Data", "sync");
            SchemaDir = Path.Combine(ContentRoot, "Schemas");
            TemplateDir = Path.Combine(ContentRoot, "Templates");
            ExportDir = Path.Combine(env.WebRootPath ?? Path.Combine(ContentRoot, "wwwroot"), "exports");

            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            lock (SyncRoot)
            {
                Directory.CreateDirectory(DataDir);
                Directory.CreateDirectory(SyncDir);
                Directory.CreateDirectory(SchemaDir);
                Directory.CreateDirectory(TemplateDir);
                Directory.CreateDirectory(ExportDir);

                if (Directory.Exists(SeedDir))
                {
                    foreach (var src in Directory.GetFiles(SeedDir, "*.xml"))
                    {
                        var dest = Path.Combine(DataDir, Path.GetFileName(src));
                        if (!File.Exists(dest))
                        {
                            AtomicCopyFile(src, dest);
                        }
                    }
                }
            }
        }

        public int ResetFromSeed()
        {
            lock (SyncRoot)
            {
                Directory.CreateDirectory(DataDir);
                int count = 0;
                if (Directory.Exists(SeedDir))
                {
                    foreach (var src in Directory.GetFiles(SeedDir, "*.xml"))
                    {
                        var dest = Path.Combine(DataDir, Path.GetFileName(src));
                        AtomicCopyFile(src, dest);
                        count++;
                    }
                }
                return count;
            }
        }

        public string DataPath(string fileName) => Path.Combine(DataDir, Path.GetFileName(fileName));
        public string SeedPath(string fileName) => Path.Combine(SeedDir, Path.GetFileName(fileName));
        public string SyncPath(string fileName) => Path.Combine(SyncDir, Path.GetFileName(fileName));
        public string SchemaPath(string fileName) => Path.Combine(SchemaDir, Path.GetFileName(fileName));
        public string TemplatePath(string fileName) => Path.Combine(TemplateDir, Path.GetFileName(fileName));
        public string ExportPath(string fileName) => Path.Combine(ExportDir, Path.GetFileName(fileName));
        public string ExportUrl(string fileName) => "/exports/" + Path.GetFileName(fileName);

        public List<string> ListDataXmlFiles()
        {
            lock (SyncRoot)
            {
                EnsureInitialized();
                return Directory.GetFiles(DataDir, "*.xml")
                    .Select(Path.GetFileName)
                    .OrderBy(n => n)
                    .ToList();
            }
        }

        public List<string> ListExportFiles()
        {
            lock (SyncRoot)
            {
                if (!Directory.Exists(ExportDir)) return new List<string>();
                return Directory.GetFiles(ExportDir)
                    .Select(Path.GetFileName)
                    .Where(n => !n.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(n => n)
                    .ToList();
            }
        }

        public static XmlReaderSettings SafeReaderSettings() => new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = false,
            IgnoreWhitespace = false
        };

        /// <summary>
        /// Loại bỏ các ký tự điều khiển bất hợp pháp theo đặc tả XML 1.0 để bảo đảm luôn sinh XML well-formed.
        /// </summary>
        public static string SanitizeXmlText(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var sb = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsHighSurrogate(c) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
                {
                    if (XmlConvert.IsXmlSurrogatePair(value[i + 1], c))
                    {
                        sb.Append(c);
                        sb.Append(value[i + 1]);
                    }
                    i++;
                }
                else if (XmlConvert.IsXmlChar(c))
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        public string ReadDataText(string fileName)
        {
            lock (SyncRoot)
            {
                return File.ReadAllText(DataPath(fileName), Encoding.UTF8);
            }
        }

        public void CopyDataFilesToSync(IEnumerable<string> fileNames)
        {
            lock (SyncRoot)
            {
                Directory.CreateDirectory(SyncDir);
                foreach (var xmlFile in fileNames)
                {
                    AtomicCopyFile(DataPath(xmlFile), SyncPath("sync_" + Path.GetFileName(xmlFile)));
                }
            }
        }

        public XDocument LoadXDoc(string fileName)
        {
            lock (SyncRoot)
            {
                string path = DataPath(fileName);
                using var reader = XmlReader.Create(path, SafeReaderSettings());
                return XDocument.Load(reader, LoadOptions.None);
            }
        }

        public XmlDocument LoadXmlDoc(string fileName)
        {
            lock (SyncRoot)
            {
                string path = DataPath(fileName);
                var doc = new XmlDocument { XmlResolver = null };
                using var reader = XmlReader.Create(path, SafeReaderSettings());
                doc.Load(reader);
                return doc;
            }
        }

        public void SaveXDoc(XDocument doc, string fileName)
        {
            lock (SyncRoot)
            {
                AtomicSaveXDoc(doc, DataPath(fileName));
            }
        }

        public void SaveXmlDoc(XmlDocument doc, string fileName)
        {
            lock (SyncRoot)
            {
                AtomicSaveXmlDoc(doc, DataPath(fileName));
            }
        }

        public void SaveExportText(string content, string fileName)
        {
            lock (SyncRoot)
            {
                AtomicSaveText(content, ExportPath(fileName));
            }
        }

        public void SaveExportXDoc(XDocument doc, string fileName)
        {
            lock (SyncRoot)
            {
                AtomicSaveXDoc(doc, ExportPath(fileName));
            }
        }

        public static void AtomicSaveXmlDoc(XmlDocument doc, string targetPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath));
            string tmp = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var writer = XmlWriter.Create(tmp, new XmlWriterSettings
                {
                    Encoding = new UTF8Encoding(false),
                    Indent = true
                }))
                {
                    doc.Save(writer);
                }
                ReplaceFileAtomic(tmp, targetPath);
            }
            finally
            {
                TryDeleteTemp(tmp);
            }
        }

        public static void AtomicSaveXDoc(XDocument doc, string targetPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath));
            string tmp = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var writer = XmlWriter.Create(tmp, new XmlWriterSettings
                {
                    Encoding = new UTF8Encoding(false),
                    Indent = true
                }))
                {
                    doc.Save(writer);
                }
                ReplaceFileAtomic(tmp, targetPath);
            }
            finally
            {
                TryDeleteTemp(tmp);
            }
        }

        public static void AtomicSaveText(string content, string targetPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath));
            string tmp = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tmp, content ?? string.Empty, new UTF8Encoding(false));
                ReplaceFileAtomic(tmp, targetPath);
            }
            finally
            {
                TryDeleteTemp(tmp);
            }
        }

        private static void AtomicCopyFile(string sourcePath, string targetPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath));
            string tmp = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.Copy(sourcePath, tmp, overwrite: true);
                ReplaceFileAtomic(tmp, targetPath);
            }
            finally
            {
                TryDeleteTemp(tmp);
            }
        }

        private static void ReplaceFileAtomic(string tempPath, string targetPath)
        {
            const int maxAttempts = 4;
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    if (File.Exists(targetPath))
                    {
                        File.Replace(tempPath, targetPath, null);
                    }
                    else
                    {
                        File.Move(tempPath, targetPath);
                    }
                    return;
                }
                catch (IOException) when (attempt < maxAttempts)
                {
                    Thread.Sleep(25 * attempt);
                }
                catch (UnauthorizedAccessException) when (attempt < maxAttempts)
                {
                    Thread.Sleep(25 * attempt);
                }
            }
        }

        private static void TryDeleteTemp(string tmp)
        {
            try
            {
                if (File.Exists(tmp)) File.Delete(tmp);
            }
            catch
            {
                // Bỏ qua lỗi dọn tệp tạm nếu đã được di chuyển
            }
        }
    }
}
