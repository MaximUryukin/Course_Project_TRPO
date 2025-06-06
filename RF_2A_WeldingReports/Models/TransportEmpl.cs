using System;
using System.Collections.Generic;

#nullable disable

namespace RF_2A_WeldingReports.Models
{
    public partial class TransportEmpl
    {
        public string PNo { get; set; }
        public string Fio { get; set; }
        public string CostCenter { get; set; }
        public string Dismissed { get; set; }
        public DateTime? DismissDate { get; set; }
        public DateTime? HiringDate { get; set; }
    }
}
