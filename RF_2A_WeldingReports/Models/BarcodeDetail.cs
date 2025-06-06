using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace RF_2A_WeldingReports.Models
{
    public class BarcodeDetail
    {
        [Required (ErrorMessage = "Укажите серийный номер")]
        [RegularExpression(@"^73\d{20}$", ErrorMessage = "Баркод состоит из 22 цифр и начинается с 73...")]
        public string Barcode { get; set; }
        public string ModelShortName { get; set; }
        public List<BarcodeDetailItem> Items { get; set; }
    }

    public class BarcodeDetailItem
    {
        public DateTime DateTime { get; set; }
        public List<OperatorLogin> OperatorLoginList { get; set; }
    }   


}
