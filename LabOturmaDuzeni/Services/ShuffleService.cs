using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using LabOturmaDuzeni.Models;

namespace LabOturmaDuzeni.Services
{
    public class ShuffleResult
    {
        public int AssignedCount { get; set; }
        public int EmptyActiveDeskCount { get; set; }
        public List<Student> UnassignedPresentStudents { get; set; }
        public List<Student> AbsentStudents { get; set; }

        public ShuffleResult()
        {
            UnassignedPresentStudents = new List<Student>();
            AbsentStudents = new List<Student>();
        }
    }

    public class ShuffleService
    {
        public ShuffleResult Shuffle(AppData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException("data");
            }

            List<Student> presentStudents = data.Students
                .Where(s => s.IsPresent)
                .ToList();

            List<Student> absentStudents = data.Students
                .Where(s => !s.IsPresent)
                .ToList();

            List<Desk> activeDesks = data.Desks
                .Where(d => d.IsActive)
                .OrderBy(d => d.Order)
                .ToList();

            // Önceki atamaları kaydet ve tüm masaları temizle (devamsızlar ve arızalılar kesinlikle boş kalır)
            Dictionary<string, string> previousByDeskId = new Dictionary<string, string>();
            foreach (Desk desk in data.Desks)
            {
                if (!string.IsNullOrEmpty(desk.AssignedStudentId))
                {
                    previousByDeskId[desk.Id] = desk.AssignedStudentId;
                    desk.LastStudentId = desk.AssignedStudentId;
                }
                else if (!string.IsNullOrEmpty(desk.LastStudentId))
                {
                    previousByDeskId[desk.Id] = desk.LastStudentId;
                }

                desk.AssignedStudentId = null;
            }

            ShuffleResult result = new ShuffleResult
            {
                AbsentStudents = absentStudents
            };

            if (activeDesks.Count == 0 || presentStudents.Count == 0)
            {
                result.UnassignedPresentStudents = presentStudents;
                result.EmptyActiveDeskCount = activeDesks.Count;
                return result;
            }

            // Mümkün olduğunca aynı masaya tekrar düşmeyi azaltan en iyi rastgele eşleştirmeyi seç
            List<Student> bestCandidate = null;
            int bestRepeatCount = int.MaxValue;
            int attempts = (activeDesks.Count > 1 && presentStudents.Count > 1) ? 25 : 1;

            for (int attempt = 0; attempt < attempts; attempt++)
            {
                List<Student> candidate = new List<Student>(presentStudents);
                FisherYatesShuffle(candidate);

                int repeats = CountRepeats(activeDesks, candidate, previousByDeskId);
                if (repeats < bestRepeatCount)
                {
                    bestRepeatCount = repeats;
                    bestCandidate = candidate;

                    if (repeats == 0)
                    {
                        break;
                    }
                }
            }

            int assignLimit = Math.Min(activeDesks.Count, bestCandidate.Count);
            for (int i = 0; i < assignLimit; i++)
            {
                activeDesks[i].AssignedStudentId = bestCandidate[i].Id;
                activeDesks[i].LastStudentId = bestCandidate[i].Id;
            }

            result.AssignedCount = assignLimit;
            result.EmptyActiveDeskCount = activeDesks.Count - assignLimit;

            if (bestCandidate.Count > assignLimit)
            {
                result.UnassignedPresentStudents = bestCandidate.Skip(assignLimit).ToList();
            }

            return result;
        }

        public static List<Student> GetUnassignedPresentStudents(AppData data)
        {
            HashSet<string> seatedIds = new HashSet<string>(
                data.Desks
                    .Where(d => d.IsActive && !string.IsNullOrEmpty(d.AssignedStudentId))
                    .Select(d => d.AssignedStudentId));

            return data.Students
                .Where(s => s.IsPresent && !seatedIds.Contains(s.Id))
                .ToList();
        }

        private static int CountRepeats(
            List<Desk> activeDesks,
            List<Student> candidateStudents,
            Dictionary<string, string> previousByDeskId)
        {
            int count = 0;
            int limit = Math.Min(activeDesks.Count, candidateStudents.Count);
            for (int i = 0; i < limit; i++)
            {
                string prevId;
                if (previousByDeskId.TryGetValue(activeDesks[i].Id, out prevId) &&
                    string.Equals(prevId, candidateStudents[i].Id, StringComparison.Ordinal))
                {
                    count++;
                }
            }

            return count;
        }

        private static void FisherYatesShuffle<T>(IList<T> list)
        {
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                for (int i = list.Count - 1; i > 0; i--)
                {
                    int j = GetRandomInt(rng, i + 1);
                    T temp = list[i];
                    list[i] = list[j];
                    list[j] = temp;
                }
            }
        }

        private static int GetRandomInt(RNGCryptoServiceProvider rng, int maxExclusive)
        {
            if (maxExclusive <= 1)
            {
                return 0;
            }

            byte[] bytes = new byte[4];
            uint limit = uint.MaxValue - (uint.MaxValue % (uint)maxExclusive);
            uint value;

            do
            {
                rng.GetBytes(bytes);
                value = BitConverter.ToUInt32(bytes, 0);
            }
            while (value >= limit);

            return (int)(value % (uint)maxExclusive);
        }
    }
}
