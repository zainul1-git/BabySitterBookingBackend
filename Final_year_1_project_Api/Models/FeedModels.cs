using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Final_year_1_project_Api.Models
{
    public class StartFeedSessionModel
    {
        public int child_id { get; set; }
        public int babysitter_id { get; set; }
        public int? hire_id { get; set; }
    }

    public class UploadFeedClipModel
    {
        public int session_id { get; set; }
        public int child_id { get; set; }
        public string base64Video { get; set; }
    }
}