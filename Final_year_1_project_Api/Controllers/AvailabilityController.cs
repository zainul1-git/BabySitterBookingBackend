using Final_year_1_project_Api.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Cors;

namespace Final_year_1_project_Api.Controllers
{
    //public class OffDaysModel
    //{
    //    public int babysitter_id { get; set; }
    //    public List<string> dates { get; set; }
    //}

    public class OffDaysModel
    {
        public int babysitter_id { get; set; }
        public List<string> dates { get; set; }
        public bool emergency { get; set; }      // naya: emergency chhutti ka ijazat
        public string reason { get; set; }       // naya: emergency ki wajah
    }

    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Availability")]
    public class AvailabilityController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        static string Hm(TimeSpan t)
        {
            return new DateTime(2000, 1, 1).Add(t).ToString("h:mm tt", CultureInfo.InvariantCulture);
        }

        // GET /api/Availability/Status?babysitterId=3
        [HttpGet]
        [Route("Status")]
        public HttpResponseMessage Status(int babysitterId)
        {
            try
            {
                var b = db.Babysitters.Where(x => x.babysitter_id == babysitterId)
                          .Select(x => new { x.on_break }).FirstOrDefault();
                if (b == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Babysitter not found");

                DateTime today = DateTime.Today;
                var days = db.OffDays
                    .Where(o => o.babysitter_id == babysitterId && o.off_date >= today)
                    .OrderBy(o => o.off_date).Select(o => o.off_date).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    on_break = b.on_break,
                    off_days = days.Select(d => d.ToString("yyyy-MM-dd")).ToList()
                });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Break ka switch
        // POST /api/Availability/SetBreak?babysitterId=3&onBreak=true
        [HttpPost]
        [Route("SetBreak")]
        public HttpResponseMessage SetBreak(int babysitterId, bool onBreak)
        {
            try
            {
                var b = db.Babysitters.Find(babysitterId);
                if (b == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Babysitter not found");

                b.on_break = onBreak;
                db.SaveChanges();

                int keeping = db.Hires.Count(h => h.babysitter_id == babysitterId &&
                                                  (h.status == "Accepted" || h.status == "InProgress"));
                return Request.CreateResponse(HttpStatusCode.OK, new { on_break = b.on_break, existing_jobs = keeping });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Off dinon ki poori fehrist (agle 120 din ke andar), purani ki jagah
        // POST /api/Availability/SaveOffDays   { "babysitter_id": 3, "dates": ["2026-12-25", "2026-12-26"] }
        //    [HttpPost]
        //    [Route("SaveOffDays")]
        //    public HttpResponseMessage SaveOffDays(OffDaysModel model)
        //    {
        //        try
        //        {
        //            if (model == null || model.babysitter_id == 0)
        //                return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is missing");

        //            int id = model.babysitter_id;
        //            DateTime today = DateTime.Today;

        //            var wanted = new List<DateTime>();
        //            foreach (string s in model.dates ?? new List<string>())
        //            {
        //                DateTime d;
        //                if (DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)
        //                    && d.Date >= today && d.Date <= today.AddDays(120))
        //                    wanted.Add(d.Date);
        //            }
        //            wanted = wanted.Distinct().ToList();
        //            if (wanted.Count > 60)
        //                return Request.CreateResponse(HttpStatusCode.BadRequest, "Please choose at most 60 days off.");

        //            var existing = db.OffDays.Where(o => o.babysitter_id == id && o.off_date >= today).ToList();
        //            var existingDates = existing.Select(o => o.off_date.Date).ToList();
        //            var toAdd = wanted.Where(d => !existingDates.Contains(d)).ToList();
        //            var toRemove = existing.Where(o => !wanted.Contains(o.off_date.Date)).ToList();

        //            // naye dinon par pehle se Accepted ya chalti job ho to off nahi lag sakta
        //            var blocked = new List<string>();
        //            foreach (DateTime d in toAdd)
        //            {
        //                DateTime day = d;
        //                var jobs = db.Hires.Where(h => h.babysitter_id == id &&
        //                                               (h.status == "Accepted" || h.status == "InProgress") &&
        //                                               h.date == day).ToList();
        //                foreach (var j in jobs)
        //                {
        //                    int? pid = j.parent_id;
        //                    string parent = db.Parents.Where(p => p.parent_id == pid).Select(p => p.full_name).FirstOrDefault();
        //                    blocked.Add("You have a job on " + d.ToString("d MMM", CultureInfo.InvariantCulture) +
        //                                " (with " + (parent ?? "a parent") + ", " +
        //                                Hm((TimeSpan)j.start_time) + " to " + Hm((TimeSpan)j.end_time) +
        //                                "). Please look at that job first.");
        //                }
        //            }
        //            if (blocked.Count > 0)
        //                return Request.CreateResponse(HttpStatusCode.BadRequest, string.Join("\n", blocked));

        //            // in dinon ki Pending requests khud Reject
        //            int rejected = 0;
        //            foreach (DateTime d in toAdd)
        //            {
        //                DateTime day = d;
        //                var pending = db.Hires.Where(h => h.babysitter_id == id && h.status == "Pending" && h.date == day).ToList();
        //                foreach (var p in pending)
        //                {
        //                    p.status = "Rejected";
        //                    p.responded_at = DateTime.Now;
        //                    rejected++;
        //                }
        //            }

        //            foreach (var o in toRemove) db.OffDays.Remove(o);
        //            foreach (DateTime d in toAdd)
        //                db.OffDays.Add(new OffDay { babysitter_id = id, off_date = d, created_at = DateTime.Now });

        //            db.SaveChanges();
        //            return Request.CreateResponse(HttpStatusCode.OK, new { saved = wanted.Count, rejected_requests = rejected });
        //        }
        //        catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        //    }
        


        // Kaam: off dinon ki fehrist save karna.
        // Naye din par Accepted booking ho to pehle 409 (app ko bookings dikhati hai).
        // Emergency=true aur wajah ke saath dobara aaye to bookings cancel, parents ko alert, fee ka record
        [HttpPost]
        [Route("SaveOffDays")]
        public HttpResponseMessage SaveOffDays(OffDaysModel model)
        {
            try
            {
                if (model == null || model.babysitter_id == 0)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is missing");

                int id = model.babysitter_id;
                DateTime today = DateTime.Today;

                // 1) tareekhein saaf karo (aaj se agle 120 din tak)
                var wanted = new List<DateTime>();
                foreach (string s in model.dates ?? new List<string>())
                {
                    DateTime d;
                    if (DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)
                        && d.Date >= today && d.Date <= today.AddDays(120))
                        wanted.Add(d.Date);
                }
                wanted = wanted.Distinct().ToList();
                if (wanted.Count > 60)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Please choose at most 60 days off.");

                var existing = db.OffDays.Where(o => o.babysitter_id == id && o.off_date >= today).ToList();
                var existingDates = existing.Select(o => o.off_date.Date).ToList();
                var toAdd = wanted.Where(d => !existingDates.Contains(d)).ToList();
                var toRemove = existing.Where(o => !wanted.Contains(o.off_date.Date)).ToList();

                // 2) naye dinon par kaun si bookings hain
                var acceptedJobs = new List<Hire>();
                foreach (DateTime d in toAdd)
                {
                    DateTime day = d;
                    var jobs = db.Hires.Where(h => h.babysitter_id == id &&
                                                   (h.status == "Accepted" || h.status == "InProgress") &&
                                                   h.date == day).ToList();
                    foreach (var j in jobs)
                    {
                        // chalti job kisi surat mein cancel nahi hoti
                        if (j.status == "InProgress")
                            return Request.CreateResponse(HttpStatusCode.BadRequest,
                                "A job is in progress on " + d.ToString("d MMM", CultureInfo.InvariantCulture) +
                                ". You cannot take leave on a day when a job is running.");
                        acceptedJobs.Add(j);
                    }
                }

                // 3) bookings hain aur emergency nahi: app ko fehrist aur fee batao (409)
                if (acceptedJobs.Count > 0 && !model.emergency)
                {
                    decimal total = 0;
                    var jobList = new List<object>();
                    foreach (var j in acceptedJobs)
                    {
                        string note;
                        decimal fee = CancelPolicy.FeeFor(db, j, out note);
                        total += fee;
                        int? pid = j.parent_id;
                        string parent = db.Parents.Where(p => p.parent_id == pid).Select(p => p.full_name).FirstOrDefault();
                        jobList.Add(new
                        {
                            hire_id = j.hire_id,
                            date = ((DateTime)j.date).ToString("d MMM", CultureInfo.InvariantCulture),
                            parent_name = parent ?? "A parent",
                            start = Hm((TimeSpan)j.start_time),
                            end = Hm((TimeSpan)j.end_time),
                            fee = fee
                        });
                    }
                    return Request.CreateResponse(HttpStatusCode.Conflict, new { needs_emergency = true, jobs = jobList, total_fee = total });
                }

                // 4) emergency: wajah zaroori, phir har booking cancel (fee aur parent ko urgent alert ke saath)
                int cancelled = 0;
                if (acceptedJobs.Count > 0)
                {
                    string reason = (model.reason ?? "").Trim();
                    if (reason.Length < 5)
                        return Request.CreateResponse(HttpStatusCode.BadRequest,
                            "Please write the reason for your emergency leave (at least 5 characters).");
                    if (reason.Length > 250) reason = reason.Substring(0, 250);

                    foreach (var j in acceptedJobs)
                    {
                        CancelHelper.CancelAndNotify(db, j, "Babysitter", "Emergency leave: " + reason, true);
                        cancelled++;
                    }
                }

                // 5) in dinon ki Pending requests khud Reject
                int rejected = 0;
                foreach (DateTime d in toAdd)
                {
                    DateTime day = d;
                    var pending = db.Hires.Where(h => h.babysitter_id == id && h.status == "Pending" && h.date == day).ToList();
                    foreach (var p in pending)
                    {
                        p.status = "Rejected";
                        p.responded_at = DateTime.Now;
                        rejected++;
                    }
                }

                // 6) off din save
                foreach (var o in toRemove) db.OffDays.Remove(o);
                foreach (DateTime d in toAdd)
                    db.OffDays.Add(new OffDay { babysitter_id = id, off_date = d, created_at = DateTime.Now });

                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK,
                    new { saved = wanted.Count, rejected_requests = rejected, cancelled_bookings = cancelled });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }
    }
    }