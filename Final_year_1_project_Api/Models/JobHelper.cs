using System;
using System.Linq;

namespace Final_year_1_project_Api.Models
{
    public static class JobHelper
    {





        // Jin jobs ki booked muddat poori ho chuki hai unhe Completed kar do
        public static void CloseExpiredJobs(BabySitterBookingandBabyMinderFypEntities1 db)

        {
            var running = db.Hires
                .Where(h => h.status == "InProgress" && h.started_at != null)
                .ToList();

            bool changed = false;

            foreach (var h in running)
            {
                if (h.start_time == null || h.end_time == null) continue;

                var planned = h.end_time.Value - h.start_time.Value;
                if (planned <= TimeSpan.Zero)
                    planned += TimeSpan.FromHours(24);   // raat 12 ke paar wali booking

                var expiresAt = h.started_at.Value + planned;

                if (DateTime.Now >= expiresAt)
                {
                    h.status = "Completed";
                    h.completed_at = expiresAt;    // rating screen par muddat bilkul booked wali dikhe
                    changed = true;
                }
            }

            if (changed)
                db.SaveChanges();
        }





        // Job ka Feed task dhoondo, na ho to bana do (purani jobs ke liye bhi kaam karega)
        public static JobTask EnsureFeedTask(BabySitterBookingandBabyMinderFypEntities1 db, int hireId)
        {
            var feed = db.JobTasks.FirstOrDefault(t => t.hire_id == hireId && t.task_name == "Feed");
            if (feed == null)
            {
                feed = new JobTask { hire_id = hireId, task_name = "Feed", created_at = DateTime.Now };
                db.JobTasks.Add(feed);
                db.SaveChanges();
            }
            return feed;
        }


    }
    
    }