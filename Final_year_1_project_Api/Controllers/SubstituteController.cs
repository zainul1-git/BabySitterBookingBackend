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
    public class SubstituteCreateModel
    {
        public int main_babysitter_id { get; set; }
        public string full_name { get; set; }
        public string relation { get; set; }
        public string phone_no { get; set; }
        public string cnic { get; set; }
        public string gender { get; set; }
        public int age { get; set; }
        public string email { get; set; }
        public string password { get; set; }
    }

    public class SubstituteSendModel
    {
        public int hire_id { get; set; }
        public int babysitter_id { get; set; }
        public int substitute_id { get; set; }
        public string reason { get; set; }
    }

    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Substitute")]
    public class SubstituteController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();
        const int ExpireHours = 6;   // parent ko jawab ke liye itne ghante
        static readonly string[] Relations = { "Brother", "Sister", "Father", "Mother", "Husband", "Other" };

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

        // ---------- 1) Babysitter apni badli ka profile banaye ----------
        // POST /api/Substitute/Create
        [HttpPost]
        [Route("Create")]
        public HttpResponseMessage Create(SubstituteCreateModel m)
        {
            try
            {
                if (m == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is missing");

                var main = db.Babysitters.Find(m.main_babysitter_id);
                if (main == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Babysitter not found");
                if (main.main_babysitter_id != null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "A substitute cannot add another substitute.");

                string name = (m.full_name ?? "").Trim();
                string email = (m.email ?? "").Trim().ToLower();
                string phone = new string((m.phone_no ?? "").Where(char.IsDigit).ToArray());
                string cnic = new string((m.cnic ?? "").Where(char.IsDigit).ToArray());
                string gender = (m.gender ?? "").Trim().ToLower();
                string relation = (m.relation ?? "").Trim();

                if (name.Length < 3) return Request.CreateResponse(HttpStatusCode.BadRequest, "Please enter the full name.");
                if (!Relations.Contains(relation)) return Request.CreateResponse(HttpStatusCode.BadRequest, "Choose how this person is related to you.");
                if (phone.Length < 10) return Request.CreateResponse(HttpStatusCode.BadRequest, "Enter a valid phone number.");
                if (cnic.Length != 13) return Request.CreateResponse(HttpStatusCode.BadRequest, "CNIC must have 13 digits.");
                if (gender != "male" && gender != "female") return Request.CreateResponse(HttpStatusCode.BadRequest, "Choose male or female.");
                if (m.age < 18 || m.age > 70) return Request.CreateResponse(HttpStatusCode.BadRequest, "A substitute must be between 18 and 70 years old.");
                if (!email.Contains("@")) return Request.CreateResponse(HttpStatusCode.BadRequest, "Enter a valid email.");
                if ((m.password ?? "").Length < 4) return Request.CreateResponse(HttpStatusCode.BadRequest, "Password must have at least 4 characters.");

                if (db.Babysitters.Count(b => b.main_babysitter_id == m.main_babysitter_id) >= 3)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "You can add at most 3 substitutes.");

                if (db.Babysitters.Any(b => b.email == email) || db.Parents.Any(p => p.email == email))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This email is already used.");

                // asli babysitter ki settings (shehar, qeemat, umar ki pasand, jagah) copy; baqi naye
                var sub = new Babysitter
                {
                    full_name = name,
                    email = email,
                    password = m.password,
                    phone_no = phone,
                    cnic = cnic,
                    gender = gender,
                    age = m.age,
                    date_of_birth = DateTime.Today.AddYears(-m.age),
                    picture = "",
                    relation = relation,
                    main_babysitter_id = main.babysitter_id,
                    experience = main.experience,
                    city = main.city,
                    address = main.address,
                    charges = main.charges,
                    min_child_age = main.min_child_age,
                    max_child_age = main.max_child_age,
                    child_gender_pref = main.child_gender_pref ?? "Any",
                    latitude = main.latitude,
                    longitude = main.longitude,
                    radius_km = main.radius_km
                };
                db.Babysitters.Add(sub);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { substitute_id = sub.babysitter_id });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // ---------- 2) Meri badliyon ki fehrist ----------
        // GET /api/Substitute/List?babysitterId=3
        [HttpGet]
        [Route("List")]
        public HttpResponseMessage List(int babysitterId)
        {
            try
            {
                var rows = db.Babysitters.Where(b => b.main_babysitter_id == babysitterId)
                    .Select(b => new { b.babysitter_id, b.full_name, b.relation, b.phone_no, b.age, b.gender, b.email })
                    .ToList();
                return Request.CreateResponse(HttpStatusCode.OK, rows);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: kya ye badli is job ke liye theek hai? null = theek, warna wajah.
        // Wohi jaanch jo asli babysitter ki hoti hai (har query chhoti aur alag, nested nahi)
        string ProblemFor(Hire hire, int subId)
        {
            DateTime day = ((DateTime)hire.date).Date;
            TimeSpan st = (TimeSpan)hire.start_time;
            TimeSpan en = (TimeSpan)hire.end_time;
            int? pid = hire.parent_id;

            if (db.BlockedBabysitters.Any(x => x.parent_id == pid && x.babysitter_id == subId))
                return "The parent has blocked this profile.";

            bool onBreak = db.Babysitters.Where(b => b.babysitter_id == subId).Select(b => b.on_break).FirstOrDefault();
            if (onBreak) return "This substitute is on a break.";
            if (db.OffDays.Any(o => o.babysitter_id == subId && o.off_date == day))
                return "This substitute has a day off on that date.";

            var kids = JobHelper.ChildIdsOf(db, hire.hire_id, hire.child_id);
            string clash = JobHelper.FindConflictMany(db, subId, kids, day, st, en, hire.hire_id);
            if (clash == "sitter") return "This substitute already has a booking at that time.";
            if (clash == "child") return "A child in this booking has another booking at that time.";

            foreach (int cid in kids)
            {
                string fit = JobHelper.ChildFitProblem(db, subId, cid);
                if (fit != null) return fit;
            }

            if (hire.job_lat.HasValue && hire.job_lng.HasValue)
            {
                var loc = db.Babysitters.Where(b => b.babysitter_id == subId)
                            .Select(b => new { b.latitude, b.longitude, b.radius_km }).FirstOrDefault();
                if (loc != null && loc.latitude.HasValue && loc.longitude.HasValue && loc.radius_km.HasValue)
                {
                    double km = JobHelper.DistanceKm(hire.job_lat.Value, hire.job_lng.Value,
                        Convert.ToDouble(loc.latitude.Value), Convert.ToDouble(loc.longitude.Value));
                    double radius = Convert.ToDouble(loc.radius_km.Value);
                    if (km > radius)
                        return "The job is " + km.ToString("F1") + " km away, outside this substitute's work area (" +
                               radius.ToString("F0") + " km).";
                }
            }

            return FeeHelper.BlockReason(db, "Babysitter", subId, "taking a job");
        }

        // ---------- 3) Is job ke liye kaun si badli ja sakti hai ----------
        // GET /api/Substitute/Options?hireId=5&babysitterId=3
        [HttpGet]
        [Route("Options")]
        public HttpResponseMessage Options(int hireId, int babysitterId)
        {
            try
            {
                var hire = db.Hires.Find(hireId);
                if (hire == null || hire.babysitter_id != babysitterId)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");
                if (hire.status != "Accepted")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "A substitute can be sent only for an upcoming accepted job.");

                var subs = db.Babysitters.Where(b => b.main_babysitter_id == babysitterId)
                    .Select(b => new { b.babysitter_id, b.full_name, b.relation }).ToList();

                var list = subs.Select(s =>
                {
                    string problem = ProblemFor(hire, s.babysitter_id);
                    return new { s.babysitter_id, s.full_name, s.relation, ok = problem == null, problem = problem };
                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // ---------- 4) Babysitter badli bhejne ki darkhast kare ----------
        // POST /api/Substitute/Send
        [HttpPost]
        [Route("Send")]
        public HttpResponseMessage Send(SubstituteSendModel model)
        {
            try
            {
                if (model == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is missing");

                string reason = (model.reason ?? "").Trim();
                if (reason.Length < 5)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Please write the reason (at least 5 characters).");
                if (reason.Length > 300) reason = reason.Substring(0, 300);

                ExpireOld();

                var hire = db.Hires.Find(model.hire_id);
                if (hire == null || hire.babysitter_id != model.babysitter_id)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");
                if (hire.status != "Accepted")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "A substitute can be sent only for an upcoming accepted job.");

                DateTime start = ((DateTime)hire.date).Date + (TimeSpan)hire.start_time;
                if (start <= DateTime.Now)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This job has already reached its start time.");

                // ye badli isi babysitter ki banayi hui honi chahiye
                if (!db.Babysitters.Any(b => b.babysitter_id == model.substitute_id && b.main_babysitter_id == model.babysitter_id))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "This is not your substitute.");

                if (db.SubstituteRequests.Any(r => r.hire_id == model.hire_id && r.status == "Pending"))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "A substitute request is already waiting for the parent.");

                string problem = ProblemFor(hire, model.substitute_id);
                if (problem != null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, problem);

                db.SubstituteRequests.Add(new SubstituteRequest
                {
                    hire_id = model.hire_id,
                    from_babysitter_id = model.babysitter_id,
                    substitute_id = model.substitute_id,
                    reason = reason,
                    status = "Pending",
                    created_at = DateTime.Now
                });
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Sent to the parent" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: purani darkhastein Expired (6 ghante guzar gaye ya job ka waqt aa gaya) aur babysitter ko khabar
        void ExpireOld()
        {
            var pending = db.SubstituteRequests.Where(r => r.status == "Pending").ToList();
            if (pending.Count == 0) return;

            var hireIds = pending.Select(r => r.hire_id).ToList();
            var hires = db.Hires.Where(h => hireIds.Contains(h.hire_id)).ToList();

            foreach (var r in pending)
            {
                var h = hires.FirstOrDefault(x => x.hire_id == r.hire_id);
                bool tooOld = (DateTime.Now - r.created_at).TotalHours > ExpireHours;
                bool gone = h == null || h.status != "Accepted" ||
                            ((DateTime)h.date).Date + (TimeSpan)h.start_time <= DateTime.Now;
                if (tooOld || gone)
                {
                    r.status = "Expired";
                    r.responded_at = DateTime.Now;
                    JobHelper.AddNotice(db, "Babysitter", r.from_babysitter_id, "Substitute request expired",
                        "The parent did not answer in time, so the booking stays with you. " +
                        "Please do the job yourself or take an emergency leave.", r.hire_id);
                }
            }
            db.SaveChanges();
        }

        // ---------- 5) Parent ke liye: jawab ke muntazir darkhastein (popup) ----------
        // GET /api/Substitute/PendingForParent?parentId=16
        [HttpGet]
        [Route("PendingForParent")]
        public HttpResponseMessage PendingForParent(int parentId)
        {
            try
            {
                ExpireOld();
                var owners = CryHelper.FamilyOwnerIds(db, parentId);

                var reqs = db.SubstituteRequests.Where(r => r.status == "Pending").ToList();
                var hireIds = reqs.Select(r => r.hire_id).ToList();
                var hires = db.Hires.Where(h => hireIds.Contains(h.hire_id)).ToList();
                var names = JobHelper.ChildNamesMap(db, hireIds);

                var list = new List<object>();
                foreach (var r in reqs)
                {
                    var h = hires.FirstOrDefault(x => x.hire_id == r.hire_id);
                    if (h == null || !h.parent_id.HasValue || !owners.Contains(h.parent_id.Value)) continue;

                    int subId = r.substitute_id;
                    int mainId = r.from_babysitter_id;
                    var sub = db.Babysitters.Where(b => b.babysitter_id == subId)
                        .Select(b => new { b.full_name, b.relation, b.age, b.gender, b.phone_no, b.cnic }).FirstOrDefault();
                    string mainName = db.Babysitters.Where(b => b.babysitter_id == mainId).Select(b => b.full_name).FirstOrDefault();
                    if (sub == null) continue;

                    string cnic = sub.cnic ?? "";
                    list.Add(new
                    {
                        req_id = r.req_id,
                        babysitter_name = mainName,
                        reason = r.reason,
                        sub_name = sub.full_name,
                        sub_relation = sub.relation,
                        sub_age = sub.age,
                        sub_gender = sub.gender,
                        sub_phone = sub.phone_no,
                        sub_cnic_end = cnic.Length >= 4 ? cnic.Substring(cnic.Length - 4) : cnic,   // poora CNIC nahi, sirf aakhri 4
                        date = ((DateTime)h.date).ToString("d MMM yyyy", CultureInfo.InvariantCulture),
                        start = Hm((TimeSpan)h.start_time),
                        end = Hm((TimeSpan)h.end_time),
                        children = names.ContainsKey(h.hire_id) ? names[h.hire_id] : "",
                        hours_left = Math.Max(0, ExpireHours - (int)(DateTime.Now - r.created_at).TotalHours)
                    });
                }
                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // ---------- 6) Parent ka jawab: manzoor ya na-manzoor ----------
        // POST /api/Substitute/Respond?reqId=4&parentId=16&approve=true
        [HttpPost]
        [Route("Respond")]
        public HttpResponseMessage Respond(int reqId, int parentId, bool approve)
        {
            try
            {
                ExpireOld();

                var r = db.SubstituteRequests.Find(reqId);
                if (r == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Request not found");
                if (r.status != "Pending")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This request is no longer pending.");

                var hire = db.Hires.Find(r.hire_id);
                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                if (hire == null || !hire.parent_id.HasValue || !owners.Contains(hire.parent_id.Value))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

                int subId = r.substitute_id;
                int mainId = r.from_babysitter_id;
                string subName = db.Babysitters.Where(b => b.babysitter_id == subId).Select(b => b.full_name).FirstOrDefault() ?? "The substitute";
                string mainName = db.Babysitters.Where(b => b.babysitter_id == mainId).Select(b => b.full_name).FirstOrDefault() ?? "The babysitter";
                int pid = hire.parent_id.Value;
                string parentName = db.Parents.Where(p => p.parent_id == pid).Select(p => p.full_name).FirstOrDefault() ?? "The parent";
                string when = ((DateTime)hire.date).ToString("d MMM", CultureInfo.InvariantCulture) + ", " +
                              Hm((TimeSpan)hire.start_time) + " to " + Hm((TimeSpan)hire.end_time);

                // na-manzoor
                if (!approve)
                {
                    r.status = "Declined";
                    r.responded_at = DateTime.Now;
                    JobHelper.AddNotice(db, "Babysitter", mainId, "Substitute not approved",
                        parentName + " did not approve " + subName + " for " + when +
                        ". The booking stays with you. Please do the job yourself or take an emergency leave.", hire.hire_id);
                    db.SaveChanges();
                    return Request.CreateResponse(HttpStatusCode.OK, new { status = "Declined" });
                }

                // manzoor: waqt ke saath cheezein badal gayi ho to dobara jaanch
                if (hire.status != "Accepted" || hire.babysitter_id != mainId)
                {
                    r.status = "Expired";
                    r.responded_at = DateTime.Now;
                    db.SaveChanges();
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This booking is no longer upcoming.");
                }

                string problem = ProblemFor(hire, subId);
                if (problem != null)
                {
                    r.status = "Expired";
                    r.responded_at = DateTime.Now;
                    JobHelper.AddNotice(db, "Babysitter", mainId, "Substitute could not be approved", problem, hire.hire_id);
                    db.SaveChanges();
                    return Request.CreateResponse(HttpStatusCode.BadRequest, problem);
                }

                // job badli ke account par muntaqil; asli babysitter yaad rakhi jati hai
                hire.original_babysitter_id = hire.babysitter_id;
                hire.babysitter_id = subId;

                hire.arrived_at = null;
                hire.arrived_by = null;
                hire.arrival_seen = false;

                r.status = "Approved";
                r.responded_at = DateTime.Now;

                JobHelper.AddNotice(db, "Babysitter", mainId, "Substitute approved",
                    parentName + " approved " + subName + " for " + when +
                    ". The job and its payment now belong to " + subName + "'s account.", hire.hire_id);
                JobHelper.AddNotice(db, "Babysitter", subId, "You have a new job",
                    mainName + " sent you for a booking on " + when + ". Find it under My Jobs, Upcoming.", hire.hire_id);

                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { status = "Approved" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }
    }
}