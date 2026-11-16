using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace FocusVeil
{
    public sealed class SettingsStore
    {
        public readonly string FilePath;
        public string LastError { get; private set; }
        public bool IsReadOnly { get; private set; }

        public SettingsStore(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) throw new ArgumentException("A settings path is required.", "filePath");
            FilePath = Path.GetFullPath(filePath);
        }

        public AppSettings Load()
        {
            LastError = null; IsReadOnly = false;
            try
            {
                using (FileStream stream = File.OpenRead(FilePath))
                {
                    if (stream.Length > 1024 * 1024) throw new SerializationException("Settings exceed one megabyte.");
                    // Accept UTF-8 JSON saved by editors that include a BOM.
                    if (stream.ReadByte() != 0xEF || stream.ReadByte() != 0xBB || stream.ReadByte() != 0xBF) stream.Position = 0;
                    AppSettings settings = (AppSettings)new DataContractJsonSerializer(typeof(AppSettings)).ReadObject(stream);
                    if (settings == null) throw new SerializationException("Settings are empty.");
                    if (settings.Version > AppSettings.SchemaVersion)
                    {
                        IsReadOnly = true; LastError = "SettingsVersionError";
                        return new AppSettings();
                    }
                    settings.Normalize(); return settings;
                }
            }
            catch (FileNotFoundException) { return new AppSettings(); }
            catch (DirectoryNotFoundException) { return new AppSettings(); }
            catch (Exception error)
            {
                if (!Expected(error)) throw;
                LastError = "SettingsReadError"; return new AppSettings();
            }
        }

        public bool Save(AppSettings settings)
        {
            if (settings == null) throw new ArgumentNullException("settings");
            if (IsReadOnly || settings.Version > AppSettings.SchemaVersion)
            { LastError = "SettingsVersionError"; return false; }
            string temporary = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                AppSettings snapshot = settings.Copy(); snapshot.Normalize();
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                using (FileStream stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    new DataContractJsonSerializer(typeof(AppSettings)).WriteObject(stream, snapshot);
                    stream.Flush(true);
                }
                if (File.Exists(FilePath)) File.Replace(temporary, FilePath, FilePath + ".bak");
                else File.Move(temporary, FilePath);
                LastError = null; return true;
            }
            catch (Exception error)
            {
                if (!Expected(error)) throw;
                LastError = "SettingsSaveError"; return false;
            }
            finally
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (System.Security.SecurityException) { }
            }
        }

        private static bool Expected(Exception error)
        {
            return error is IOException || error is UnauthorizedAccessException || error is System.Security.SecurityException ||
                error is SerializationException || error is System.Xml.XmlException;
        }
    }
}
