using System;
using System.Collections.Generic;

#nullable disable

namespace RF_2A_WeldingReports.Models
{
    public partial class Repair
    {
        public string Product { get; set; }
        public string Serial { get; set; }
        public short St { get; set; }
        public short Count { get; set; }
        public string Tcode { get; set; }
        public short? Rejectst { get; set; }
        public string Rid { get; set; }
        public string Rcode { get; set; }
        public DateTime Rtime { get; set; }
        public short? Line { get; set; }
        public string Backup { get; set; }
        public DateTime? InsertTime { get; set; }
    }
}
