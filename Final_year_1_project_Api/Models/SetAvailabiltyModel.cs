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
        public List<AvailabilitySlot> slots { get; set; }
    }
}