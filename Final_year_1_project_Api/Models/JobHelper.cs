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

            // IN APP TIME EXTENSION K LIE
            DateTime graceCutoff = DateTime.Now.AddMinutes(-10);

            foreach (var h in running)
            {
                if (h.start_time == null || h.end_time == null) continue;

                var planned = h.end_time.Value - h.start_time.Value;
                if (planned <= TimeSpan.Zero)
                    planned += TimeSpan.FromHours(24);   // raat 12 ke paar wali booking

                var expiresAt = h.started_at.Value + planned;

                if (DateTime.Now >= expiresAt)
                {
                    // extension ka jawab abhi aana baaki ho (10 minute tak) to job khatam na karo
                    // IN APP TIME EXTENSION WALA WORK
                    bool waitingForAnswer = db.ExtensionRequests.Any(x => x.hire_id == h.hire_id &&
                                              x.status == "Pending" && x.requested_at > graceCutoff);
                    if (waitingForAnswer) continue;


                    h.status = "Completed";
                    h.completed_at = expiresAt;    // rating screen par muddat bilkul booked wali dikhe
                    changed = true;
                    SettleAmount(db, h);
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



        // "sitter", "child" ya null (koi takrao nahi)
        public static string FindConflict(BabySitterBookingandBabyMinderFypEntities1 db,
            int babysitterId, int? childId, DateTime date, TimeSpan start, TimeSpan end, int excludeHireId = 0)
        {
            DateTime day = date.Date;
            string[] active = { "Accepted", "InProgress" };

            bool sitterBusy = db.Hires.Any(h => h.hire_id != excludeHireId &&
                h.babysitter_id == babysitterId && active.Contains(h.status) &&
                h.date == day && h.start_time < end && h.end_time > start);
            if (sitterBusy) return "sitter";

            if (childId.HasValue)
            {
                int cid = childId.Value;
                bool childBusy = db.Hires.Any(h => h.hire_id != excludeHireId &&
                    h.child_id == cid && active.Contains(h.status) &&
                    h.date == day && h.start_time < end && h.end_time > start);
                if (childBusy) return "child";
            }
            return null;
        }

        // Accept ke baad: usi babysitter ya usi bachay ki baaqi overlapping Pending requests khud Reject
        public static void RejectOverlappingPending(BabySitterBookingandBabyMinderFypEntities1 db, Hire accepted)
        {
            DateTime day = ((DateTime)accepted.date).Date;
            TimeSpan st = (TimeSpan)accepted.start_time;
            TimeSpan en = (TimeSpan)accepted.end_time;
            int sitter = (int)accepted.babysitter_id;
            int? child = accepted.child_id;
            int id = accepted.hire_id;

            var others = db.Hires.Where(h => h.hire_id != id && h.status == "Pending" &&
                h.date == day && h.start_time < en && h.end_time > st &&
                (h.babysitter_id == sitter || (child != null && h.child_id == child))).ToList();

            foreach (var o in others)
            {
                o.status = "Rejected";
                o.responded_at = DateTime.Now;
            }
            if (others.Count > 0) db.SaveChanges();
        }


        public static decimal RateOf(BabySitterBookingandBabyMinderFypEntities1 db, Hire h)
        {
            if (h.rate_per_hour != null) return h.rate_per_hour.Value;
            int? sid = h.babysitter_id;
            return Convert.ToDecimal(db.Babysitters.Where(b => b.babysitter_id == sid).Select(b => b.charges).FirstOrDefault());
        }

        // rakam = qeemat x booking ke ghante (extension samet)
        public static decimal AmountFor(BabySitterBookingandBabyMinderFypEntities1 db, Hire h)
        {
            TimeSpan st = (TimeSpan)h.start_time;
            TimeSpan en = (TimeSpan)h.end_time;
            double minutes = (en - st).TotalMinutes;
            if (minutes < 0) minutes += 1440;
            return Math.Round(RateOf(db, h) * (decimal)minutes / 60m, 0);
        }

        // Job Completed hote hi rakam hamesha ke liye save (caller SaveChanges karta hai)
        public static void SettleAmount(BabySitterBookingandBabyMinderFypEntities1 db, Hire h)
        {
            if (h.final_amount == null)
                h.final_amount = AmountFor(db, h);
        }


        // do jagahon ke beech faasla (km), Haversine
        public static double DistanceKm(double lat1, double lng1, double lat2, double lng2)
        {
            const double R = 6371.0;
            double dLat = (lat2 - lat1) * Math.PI / 180.0;
            double dLng = (lng2 - lng1) * Math.PI / 180.0;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                       Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
            return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }


        // null = bachha is babysitter ki pasand mein aata hai, warna wajah ka text
        public static string ChildFitProblem(BabySitterBookingandBabyMinderFypEntities1 db, int babysitterId, int childId)
        {
            var b = db.Babysitters.Where(x => x.babysitter_id == babysitterId)
                .Select(x => new { x.min_child_age, x.max_child_age, x.child_gender_pref }).FirstOrDefault();
            var c = db.Children.Where(x => x.child_id == childId)
                .Select(x => new { x.name, x.age, x.gender }).FirstOrDefault();
            if (b == null || c == null) return null;

            int? minAge = b.min_child_age;
            int? maxAge = b.max_child_age;
            int age = Convert.ToInt32(c.age);
            string name = c.name;

            // dono 0 ho to matlab pasand set nahi
            bool ageSet = maxAge.HasValue && !(maxAge.Value == 0 && (minAge ?? 0) == 0);
            if (ageSet)
            {
                if (age > maxAge.Value)
                    return name + " (" + age + " years) is older than the maximum age this babysitter accepts (" + maxAge.Value + " years).";
                if (minAge.HasValue && age < minAge.Value)
                    return name + " (" + age + " years) is younger than the minimum age this babysitter accepts (" + minAge.Value + " years).";
            }

            string pref = b.child_gender_pref ?? "Any";
            string cg = (c.gender ?? "").Trim().ToLower();
            if (pref == "Male" || pref == "Female")
            {
                if (cg.Length == 0)
                    return name + "'s gender is not set. Please add it in the child's profile.";
                if (pref == "Male" && cg != "male")
                    return name + " cannot be accepted: this babysitter takes boys only.";
                if (pref == "Female" && cg != "female")
                    return name + " cannot be accepted: this babysitter takes girls only.";
            }
            return null;
        }

    }
    
    }