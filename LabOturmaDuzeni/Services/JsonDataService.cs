using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using LabOturmaDuzeni.Models;

namespace LabOturmaDuzeni.Services
{
    public class JsonDataService
    {
        public const int DefaultDeskCount = 20;
        private readonly string _dataFilePath;

        public string DataFilePath
        {
            get { return _dataFilePath; }
        }

        public JsonDataService(string customPath = null)
        {
            if (!string.IsNullOrWhiteSpace(customPath))
            {
                _dataFilePath = customPath;
            }
            else
            {
                _dataFilePath = ResolveWritableDataPath();
            }
        }

        private static string ResolveWritableDataPath()
        {
            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            string localCandidate = Path.Combine(appDir, "lab_data.json");

            try
            {
                string probePath = Path.Combine(appDir, ".write_test_" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probePath, string.Empty);
                File.Delete(probePath);
                return localCandidate;
            }
            catch
            {
                string fallbackDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "LabOturmaDuzeni");
                Directory.CreateDirectory(fallbackDir);
                return Path.Combine(fallbackDir, "lab_data.json");
            }
        }

        public AppData Load()
        {
            if (!File.Exists(_dataFilePath))
            {
                AppData initial = CreateDefaultData();
                Save(initial);
                return initial;
            }

            try
            {
                AppData loaded = DeserializeFromFile(_dataFilePath);
                NormalizeData(loaded);
                return loaded;
            }
            catch
            {
                string backupPath = _dataFilePath + ".bak";
                if (File.Exists(backupPath))
                {
                    try
                    {
                        AppData recovered = DeserializeFromFile(backupPath);
                        NormalizeData(recovered);
                        return recovered;
                    }
                    catch
                    {
                        // Yedek de okunamazsa varsayılana dön
                    }
                }

                AppData fallback = CreateDefaultData();
                return fallback;
            }
        }

        public void Save(AppData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException("data");
            }

            NormalizeData(data);
            data.LastSavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            string directory = Path.GetDirectoryName(_dataFilePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = _dataFilePath + ".tmp";
            string backupPath = _dataFilePath + ".bak";

            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppData));

            using (FileStream fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = JsonReaderWriterFactory.CreateJsonWriter(fs, Encoding.UTF8, false, true, "  "))
            {
                serializer.WriteObject(writer, data);
                writer.Flush();
            }

            if (File.Exists(_dataFilePath))
            {
                File.Copy(_dataFilePath, backupPath, true);
                File.Delete(_dataFilePath);
            }

            File.Move(tempPath, _dataFilePath);
        }

        public static AppData CreateDefaultData()
        {
            AppData data = new AppData();
            data.GridColumns = 4;
            data.Desks = CreateDefaultDesks(DefaultDeskCount);
            return data;
        }

        public static List<Desk> CreateDefaultDesks(int count)
        {
            List<Desk> desks = new List<Desk>();
            for (int i = 1; i <= count; i++)
            {
                desks.Add(new Desk
                {
                    Name = "Masa " + i,
                    Order = i,
                    IsActive = true
                });
            }

            return desks;
        }

        private static AppData DeserializeFromFile(string path)
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppData));
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                return (AppData)serializer.ReadObject(fs);
            }
        }

        public static void NormalizeData(AppData data)
        {
            if (data.Students == null)
            {
                data.Students = new List<Student>();
            }

            if (data.Desks == null)
            {
                data.Desks = new List<Desk>();
            }

            if (data.GridColumns < 2 || data.GridColumns > 8)
            {
                data.GridColumns = 4;
            }

            HashSet<string> validPresentStudentIds = new HashSet<string>();
            foreach (Student student in data.Students)
            {
                if (string.IsNullOrWhiteSpace(student.Id))
                {
                    student.Id = Guid.NewGuid().ToString("N");
                }

                student.SchoolNumber = (student.SchoolNumber ?? string.Empty).Trim();
                student.FullName = (student.FullName ?? string.Empty).Trim();

                if (student.IsPresent)
                {
                    validPresentStudentIds.Add(student.Id);
                }
            }

            HashSet<string> seenAssigned = new HashSet<string>();
            int order = 1;
            foreach (Desk desk in data.Desks.OrderBy(d => d.Order))
            {
                if (string.IsNullOrWhiteSpace(desk.Id))
                {
                    desk.Id = Guid.NewGuid().ToString("N");
                }

                if (string.IsNullOrWhiteSpace(desk.Name))
                {
                    desk.Name = "Masa " + order;
                }

                desk.Order = order++;

                // Arızalı masalarda veya devamsız/silinmiş öğrencilerde atamayı temizle
                if (!desk.IsActive ||
                    string.IsNullOrEmpty(desk.AssignedStudentId) ||
                    !validPresentStudentIds.Contains(desk.AssignedStudentId) ||
                    !seenAssigned.Add(desk.AssignedStudentId))
                {
                    desk.AssignedStudentId = null;
                }
            }
        }
    }
}
