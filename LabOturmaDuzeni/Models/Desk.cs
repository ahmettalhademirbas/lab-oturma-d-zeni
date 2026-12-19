using System;
using System.Runtime.Serialization;

namespace LabOturmaDuzeni.Models
{
    [DataContract]
    public class Desk
    {
        [DataMember(Order = 1)]
        public string Id { get; set; }

        [DataMember(Order = 2)]
        public string Name { get; set; }

        [DataMember(Order = 3)]
        public int Order { get; set; }

        [DataMember(Order = 4)]
        public bool IsActive { get; set; }

        [DataMember(Order = 5)]
        public string AssignedStudentId { get; set; }

        [DataMember(Order = 6)]
        public string LastStudentId { get; set; }

        public Desk()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = string.Empty;
            IsActive = true;
            AssignedStudentId = null;
            LastStudentId = null;
        }
    }
}
