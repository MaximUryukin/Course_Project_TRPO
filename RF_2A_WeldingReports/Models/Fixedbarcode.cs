using System;
using System.Collections.Generic;

#nullable disable

namespace RF_2A_WeldingReports.Models
{
    public partial class Fixedbarcode
    {
        public string Product { get; set; }
        public string Serial { get; set; }
        public short Location { get; set; }
        public DateTime Time { get; set; }
        public string Backup { get; set; }
    }
}
