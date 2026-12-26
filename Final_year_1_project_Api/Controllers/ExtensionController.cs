using Final_year_1_project_Api.Models;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Cors;

namespace Final_year_1_project_Api.Controllers
{
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Extension")]
    public class ExtensionController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();
        const int ExpireMinutes = 10;

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        static string Hm(TimeSpan t)
        {
            return new DateTime(2000, 1, 1).Add(t).ToString("h:mm tt");
        }

        decimal RateOf(Hire h)
        {
            if (h.rate_per_hour != null) return h.rate_per_hour.Value;
            int? sid = h.babysitter_id;
            return Convert.ToDecimal(db.Babysitters.Where(b => b.babysitter_id == sid).Select(b => b.charges).FirstOrDefault());
        }

        decimal AmountFor(Hire h)
        {
            TimeSpan st = (TimeSpan)h.start_time;
            TimeSpan en = (TimeSpan)h.end_time;
            double minutes = (en - st).TotalMinutes;
            if (minutes < 0) minutes += 1440;
            return Math.Round(RateOf(h) * (decimal)minutes / 60m, 0);
        }

        void ExpireOld()
        {
            var cutoff = DateTime.Now.AddMinutes(-ExpireMinutes);
            var old = db.ExtensionRequests.Where(x => x.status == "Pending" && x.requested_at < cutoff).ToList();
            foreach (var x in old) { x.status = "Expired"; x.responded_at = DateTime.Now; }
            if (old.Count > 0) db.SaveChanges();
        }

        // null = theek hai, warna wajah ka text
        string CheckExtendable(Hire hire, int minutes)
        {
            if (hire.status != "InProgress") return "The job is not in progress.";

            TimeSpan curEnd = (TimeSpan)hire.end_time;
            TimeSpan newEnd = curEnd.Add(TimeSpan.FromMinutes(minutes));
            if (newEnd >= TimeSpan.FromHours(24)) return "The time cannot be extended past midnight.";

            DateTime day = ((DateTime)hire.date).Date;
            int sid = (int)hire.babysitter_id;
            int? cid = hire.child_id;
            int thisId = hire.hire_id;

            //string clash = JobHelper.FindConflict(db, sid, cid, day, curEnd, newEnd, thisId);

            string clash = JobHelper.FindConflictMany(db, sid, JobHelper.ChildIdsOf(db, thisId, cid), day, curEnd, newEnd, thisId);
            if (clash == "sitter")
            {
                TimeSpan? next = db.Hires
                    .Where(h => h.hire_id != thisId && h.babysitter_id == sid &&
                                (h.status == "Accepted" || h.status == "InProgress") &&
                                h.date == day && h.start_time >= curEnd)
                    .OrderBy(h => h.start_time)
                    .Select(h => h.start_time)
                    .FirstOrDefault();

                if (next.HasValue)
                {
                    int max = (int)(next.Value - curEnd).TotalMinutes;
                    if (max < 5)
                        return "The babysitter has another booking right after this job, so the time cannot be extended.";
                    return "The babysitter has another booking at " + Hm(next.Value) +
                           ". You can extend by at most " + max + " minutes.";
                }
                return "The babysitter is booked at that time.";
            }
            if (clash == "child") return "This child has another booking at that time.";
            return null;
        }

        // Parent waqt barhane ki request bheje
        // POST /api/Extension/Request?hireId=5&parentId=16&minutes=60
        [HttpPost]
        [Route("Request")]
        public HttpResponseMessage RequestMore(int hireId, int parentId, int minutes)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db);
                ExpireOld();

                var hire = db.Hires.Find(hireId);
                if (hire == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");

                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                if (hire.parent_id == null || !owners.Contains(hire.parent_id.Value))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

                //if (minutes < 15 || minutes > 240 || minutes % 15 != 0)
                //    return Request.CreateResponse(HttpStatusCode.BadRequest, "Choose between 15 minutes and 4 hours.");

                if (minutes < 5 || minutes > 240)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Choose between 5 minutes and 4 hours.");

                if (db.ExtensionRequests.Any(x => x.hire_id == hireId && x.status == "Pending"))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "You already have a pending extension request for this job.");

                string problem = CheckExtendable(hire, minutes);
                if (problem != null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, problem);

                var ext = new ExtensionRequest { hire_id = hireId, minutes = minutes, status = "Pending", requested_at = DateTime.Now };
                db.ExtensionRequests.Add(ext);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { ext_id = ext.ext_id });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // Babysitter ke liye: jo requests jawab ki muntazir hain
        // GET /api/Extension/PendingForBabysitter?babysitterId=3
        [HttpGet]
        [Route("PendingForBabysitter")]
        public HttpResponseMessage PendingForBabysitter(int babysitterId)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db);
                ExpireOld();

                var rows = (from x in db.ExtensionRequests
                            join h in db.Hires on x.hire_id equals h.hire_id
                            where x.status == "Pending" && h.babysitter_id == babysitterId && h.status == "InProgress"
                            select new { x, h }).ToList();

                var list = rows.Select(r =>
                {
                    decimal rate = RateOf(r.h);
                    TimeSpan st = (TimeSpan)r.h.start_time;
                    TimeSpan curEnd = (TimeSpan)r.h.end_time;
                    int? pid = r.h.parent_id;
                    int? cid = r.h.child_id;
                    string parent = db.Parents.Where(p => p.parent_id == pid).Select(p => p.full_name).FirstOrDefault();
                    string child = db.Children.Where(c => c.child_id == cid).Select(c => c.name).FirstOrDefault();
                    int left = Math.Max(0, ExpireMinutes * 60 - (int)(DateTime.Now - r.x.requested_at).TotalSeconds);
                    double totalMin = (curEnd - st).TotalMinutes + r.x.minutes;

                    return new
                    {
                        r.x.ext_id,
                        r.x.minutes,
                        parent_name = parent,
                        child_name = child,
                        current_end = Hm(curEnd),
                        new_end = Hm(curEnd.Add(TimeSpan.FromMinutes(r.x.minutes))),
                        extra_amount = Math.Round(rate * r.x.minutes / 60m, 0),
                        total_amount = Math.Round(rate * (decimal)totalMin / 60m, 0),
                        seconds_left = left
                    };
                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // Babysitter ka jawab
        // POST /api/Extension/Respond?extId=2&babysitterId=3&accept=true
        [HttpPost]
        [Route("Respond")]
        public HttpResponseMessage Respond(int extId, int babysitterId, bool accept)
        {
            try
            {
                ExpireOld();

                var ext = db.ExtensionRequests.Find(extId);
                if (ext == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Request not found");

                var hire = db.Hires.Find(ext.hire_id);
                if (hire == null || hire.babysitter_id != babysitterId)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

                if (ext.status != "Pending")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This request is no longer pending.");

                if (!accept)
                {
                    ext.status = "Declined";
                    ext.responded_at = DateTime.Now;
                    db.SaveChanges();
                    return Request.CreateResponse(HttpStatusCode.OK, new { message = "Declined" });
                }

                string problem = CheckExtendable(hire, ext.minutes);
                if (problem != null)
                {
                    ext.status = "Declined";
                    ext.responded_at = DateTime.Now;
                    db.SaveChanges();
                    return Request.CreateResponse(HttpStatusCode.BadRequest, problem);
                }

                // job ka khatam hone ka waqt aage: auto-end aur takrao ki jaanch khud naye waqt ko dekhengi
                hire.end_time = ((TimeSpan)hire.end_time).Add(TimeSpan.FromMinutes(ext.minutes));
                hire.extended_minutes = hire.extended_minutes + ext.minutes;
                if (hire.rate_per_hour == null) hire.rate_per_hour = RateOf(hire);

                ext.status = "Accepted";
                ext.responded_at = DateTime.Now;
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    message = "Extended",
                    new_end = Hm((TimeSpan)hire.end_time),
                    amount = AmountFor(hire)
                });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // Dono taraf ki panel ke liye: waqt, qeemat, rakam, intezar ya aakhri jawab
        // GET /api/Extension/State?hireId=5
        [HttpGet]
        [Route("State")]
        public HttpResponseMessage State(int hireId)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db);
                ExpireOld();

                var hire = db.Hires.Find(hireId);
                if (hire == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");

                var pending = db.ExtensionRequests
                    .Where(x => x.hire_id == hireId && x.status == "Pending")
                    .OrderByDescending(x => x.requested_at).FirstOrDefault();
                var last = db.ExtensionRequests
                    .Where(x => x.hire_id == hireId && x.status != "Pending")
                    .OrderByDescending(x => x.requested_at).FirstOrDefault();

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    status = hire.status,
                    start = Hm((TimeSpan)hire.start_time),
                    end = Hm((TimeSpan)hire.end_time),
                    extended_minutes = hire.extended_minutes,
                    rate_per_hour = RateOf(hire),
                    amount = AmountFor(hire),
                    pending = pending == null ? null : new
                    {
                        pending.ext_id,
                        pending.minutes,
                        seconds_left = Math.Max(0, ExpireMinutes * 60 - (int)(DateTime.Now - pending.requested_at).TotalSeconds)
                    },
                    last = last == null ? null : new { last.status, last.minutes }
                });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }
    }
}