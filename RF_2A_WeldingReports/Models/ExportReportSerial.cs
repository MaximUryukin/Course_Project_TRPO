using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace RF_2A_WeldingReports.Models
{
    public class ExportReportSerial
    {
        [Display(Name = "Серийный номер")]
        public string Barcode { get; set; }
        [Display(Name = "Время пайки")]
        public DateTime? WeldingTime { get; set; }
        public OperatorLogin OperLogin { get; set; }
    }
}
