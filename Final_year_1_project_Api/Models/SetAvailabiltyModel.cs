using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Final_year_1_project_Api.Models
{
    public class SetAvailabiltyModel
    {
        public int babysitter_id { get; set; }
        public string city { get; set; }  // 🔥 City add karo
        public double? latitude { get; set; }    // 🔥 NEW
        public double? longitude { get; set; }   // 🔥 NEW
        public double? radius_km { get; set; }   // 🔥 NEW
        public List<AvailabilitySlot> slots { get; set; }
    }
}