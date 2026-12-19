using System.Collections.Generic;
using System.Runtime.Serialization;

namespace LabOturmaDuzeni.Models
{
    [DataContract]
    public class AppData
    {
        [DataMember(Order = 1)]
        public List<Student> Students { get; set; }

        [DataMember(Order = 2)]
        public List<Desk> Desks { get; set; }

        [DataMember(Order = 3)]
        public int GridColumns { get; set; }

        [DataMember(Order = 4)]
        public string LastSavedAt { get; set; }

        public AppData()
        {
            Students = new List<Student>();
            Desks = new List<Desk>();
            GridColumns = 4;
            LastSavedAt = string.Empty;
        }
    }
}
