using System;
using System.Runtime.Serialization;

namespace LabOturmaDuzeni.Models
{
    [DataContract]
    public class Student
    {
        [DataMember(Order = 1)]
        public string Id { get; set; }

        [DataMember(Order = 2)]
        public string SchoolNumber { get; set; }

        [DataMember(Order = 3)]
        public string FullName { get; set; }

        [DataMember(Order = 4)]
        public bool IsPresent { get; set; }

        public Student()
        {
            Id = Guid.NewGuid().ToString("N");
            SchoolNumber = string.Empty;
            FullName = string.Empty;
            IsPresent = true;
        }

        public string DisplayLabel
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(SchoolNumber))
                {
                    return SchoolNumber.Trim() + " - " + FullName.Trim();
                }

                return (FullName ?? string.Empty).Trim();
            }
        }

        public override string ToString()
        {
            return DisplayLabel;
        }
    }
}
