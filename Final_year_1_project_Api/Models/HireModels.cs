using System;

using System.Collections.Generic;

namespace Final_year_1_project_Api.Models
{
    public class HireRequestModel
    {
        public int parent_id { get; set; }
        public int babysitter_id { get; set; }
        public int? child_id { get; set; }
        public DateTime date { get; set; }
        public string start_time { get; set; }
        public string end_time { get; set; }
        public List<string> tasks { get; set; }

        public List<int> child_ids { get; set; }

        public double? job_lat { get; set; }
        public double? job_lng { get; set; }
        public string job_address { get; set; }
    }

    public class RespondToRequestModel
    {
        public int hire_id { get; set; }
        public string status { get; set; }

        public string reason { get; set; }
    }

    public class SubmitRatingModel
    {
        public int hire_id { get; set; }
        public int parent_id { get; set; }
        public int babysitter_id { get; set; }
        public int? child_id { get; set; }
        public int rating { get; set; }
        public string comment { get; set; }
    }

    public class UploadImageModel
    {
        public string base64Image { get; set; }
    }


    // ye kaam rating k lie kia hai parent side se
    public class SubmitParentRatingModel
    {
        public int hire_id { get; set; }
        public int parent_id { get; set; }
        public int babysitter_id { get; set; }
        public int rating { get; set; }
        public string comment { get; set; }
    }
}