using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using LabOturmaDuzeni.Models;

namespace LabOturmaDuzeni.Services
{
    public static class BulkStudentParser
    {
        private static readonly Regex LeadingNumberPattern = new Regex(
            @"^\s*(\d{1,10})\s*(?:[-–—.,;:\t]+|\s+)\s*(.+?)\s*$",
            RegexOptions.Compiled);

        public static List<Student> Parse(string rawText)
        {
            List<Student> parsed = new List<Student>();
            if (string.IsNullOrWhiteSpace(rawText))
            {
                return parsed;
            }

            string[] lines = rawText.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                string schoolNo = string.Empty;
                string fullName = string.Empty;

                // 1) Excel / e-Okul sekme (Tab) ayrımlı satırlar
                if (line.Contains("\t"))
                {
                    string[] parts = line.Split('\t')
                        .Select(p => p.Trim())
                        .Where(p => !string.IsNullOrEmpty(p))
                        .ToArray();

                    if (parts.Length >= 2 && IsAllDigits(parts[0]))
                    {
                        schoolNo = parts[0];
                        fullName = string.Join(" ", parts.Skip(1));
                    }
                    else if (parts.Length >= 2 && IsAllDigits(parts[parts.Length - 1]))
                    {
                        schoolNo = parts[parts.Length - 1];
                        fullName = string.Join(" ", parts.Take(parts.Length - 1));
                    }
                    else
                    {
                        fullName = string.Join(" ", parts);
                    }
                }
                else
                {
                    // 2) "101 - Ahmet Yılmaz", "101; Ahmet Yılmaz", "101 Ahmet Yılmaz"
                    Match match = LeadingNumberPattern.Match(line);
                    if (match.Success)
                    {
                        schoolNo = match.Groups[1].Value.Trim();
                        fullName = NormalizeSpaces(match.Groups[2].Value);
                    }
                    else
                    {
                        // 3) Sadece Ad Soyad
                        fullName = NormalizeSpaces(line);
                    }
                }

                if (string.IsNullOrWhiteSpace(fullName))
                {
                    continue;
                }

                // Olası tablo başlık satırını atla
                string lower = fullName.ToLowerInvariant();
                if (string.IsNullOrEmpty(schoolNo) &&
                    (lower == "ad soyad" || lower == "adı soyadı" || lower == "öğrenci adı"))
                {
                    continue;
                }

                parsed.Add(new Student
                {
                    SchoolNumber = schoolNo,
                    FullName = fullName,
                    IsPresent = true
                });
            }

            return parsed;
        }

        private static bool IsAllDigits(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            for (int i = 0; i < text.Length; i++)
            {
                if (!char.IsDigit(text[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static string NormalizeSpaces(string text)
        {
            return Regex.Replace(text.Trim(), @"\s+", " ");
        }
    }
}
