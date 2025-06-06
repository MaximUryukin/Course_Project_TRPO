using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace RF_2A_WeldingReports.Models
{
    public partial class OperatorLogin
    {
        public int Id { get; set; }

        [Display(Name = "BR")]
        public string OperatorId { get; set; }

        [NotMapped]
        [Display(Name = "ФИО")]
        public string FIO { get; set; }
        public int Line { get; set; }
        [Display(Name = "Location")]
        public int Station { get; set; }
        [NotMapped]
        [Display(Name = "Станция")]
        public int? LocStation { get { return GetLocStation(Station); } }
        [Display(Name = "Время входа")]
        public DateTime LoginTime { get; set; }
        [NotMapped]
        [Display(Name = "Время входа")]
        public DateTime? LoginTimeV { get { return LoginTime > DateTime.MinValue ? LoginTime : null; } }
        [Display(Name = "Время выхода")]
        public DateTime? LogoutTime { get; set; }
        [Display(Name = "Точки пайки")]
        public string WeldingPoints { get; set; }

        private static int? GetLocStation(int globalLocation)
        {
            Dictionary<int, int> stationNumbers = new();
            stationNumbers.Add(2, 1);
            stationNumbers.Add(3, 2);
            stationNumbers.Add(18, 3);
            stationNumbers.Add(19, 4);
            if (stationNumbers.ContainsKey(globalLocation)) return stationNumbers[globalLocation];
            else return null;
        }
    }

    
}
