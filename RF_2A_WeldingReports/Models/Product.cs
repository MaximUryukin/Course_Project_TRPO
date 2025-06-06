using System;
using System.Collections.Generic;

#nullable disable

namespace RF_2A_WeldingReports.Models
{
    public partial class Product
    {
        public string Product1 { get; set; }
        public string Custproduct { get; set; }
        public string Shortname { get; set; }
        public short? Capacity { get; set; }
        public string Model { get; set; }
        public string Producttype { get; set; }
        public string Productname { get; set; }
        public string Ean { get; set; }
        public string Eanr { get; set; }
        public string Color { get; set; }
        public string Version { get; set; }
        public string Lighting { get; set; }
        public string Componentmodel { get; set; }
    }
}
