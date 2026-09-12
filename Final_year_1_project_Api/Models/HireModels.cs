using System;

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
    }

    public class RespondToRequestModel
    {
        public int hire_id { get; set; }
        public string status { get; set; }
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
}