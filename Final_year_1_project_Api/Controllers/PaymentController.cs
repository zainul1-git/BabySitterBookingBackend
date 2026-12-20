using Final_year_1_project_Api.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Cors;

namespace Final_year_1_project_Api.Controllers
{
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Payment")]
    public class PaymentController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();
        static readonly string[] Methods = { "Cash", "JazzCash", "Easypaisa", "Bank" };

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

        decimal AmountOf(Hire h)
        {
            return h.final_amount != null ? h.final_amount.Value : JobHelper.AmountFor(db, h);
        }

        string ParentName(int? id)
        {
            return db.Parents.Where(p => p.parent_id == id).Select(p => p.full_name).FirstOrDefault();
        }

        string SitterName(int? id)
        {
            return db.Babysitters.Where(b => b.babysitter_id == id).Select(b => b.full_name).FirstOrDefault();
        }

        // GET /api/Payment/State?hireId=5
        [HttpGet]
        [Route("State")]
        public HttpResponseMessage State(int hireId)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db);
                var h = db.Hires.Find(hireId);
                if (h == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    hire_id = h.hire_id,
                    status = h.status,
                    payment_status = h.payment_status ?? "Unpaid",
                    amount = AmountOf(h),
                    method = h.payment_method,
                    reference = h.payment_reference,
                    paid_at = h.paid_at,
                    confirmed_at = h.confirmed_at,
                    parent_name = ParentName(h.parent_id),
                    babysitter_name = SitterName(h.babysitter_id),
                    date = h.date,
                    start = Hm((TimeSpan)h.start_time),
                    end = Hm((TimeSpan)h.end_time)
                });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Parent: "maine pay kar diya"
        // POST /api/Payment/MarkPaid?hireId=5&parentId=16&method=Cash&reference=
        [HttpPost]
        [Route("MarkPaid")]
        public HttpResponseMessage MarkPaid(int hireId, int parentId, string method, string reference = "")
        {
            try
            {
                var h = db.Hires.Find(hireId);
                if (h == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");

                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                if (h.parent_id == null || !owners.Contains(h.parent_id.Value))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

                if (h.status != "Completed")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Payment can be made only after the job is completed.");

                string ps = h.payment_status ?? "Unpaid";
                if (ps == "Paid")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Already marked as paid. Waiting for the babysitter to confirm.");
                if (ps == "Confirmed")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This job is already paid and confirmed.");

                if (!Methods.Contains(method))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Choose Cash, JazzCash, Easypaisa or Bank.");

                reference = (reference ?? "").Trim();
                if (reference.Length > 50) reference = reference.Substring(0, 50);
                if (method != "Cash" && reference.Length == 0)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Enter the transaction reference number.");

                JobHelper.SettleAmount(db, h);
                h.payment_status = "Paid";
                h.payment_method = method;
                h.payment_reference = reference.Length == 0 ? null : reference;
                h.paid_at = DateTime.Now;
                h.confirmed_at = null;
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Payment recorded", amount = AmountOf(h) });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Babysitter: "mujhe mil gaye" ya "nahi mile"
        // POST /api/Payment/Confirm?hireId=5&babysitterId=3&received=true
        [HttpPost]
        [Route("Confirm")]
        public HttpResponseMessage Confirm(int hireId, int babysitterId, bool received)
        {
            try
            {
                var h = db.Hires.Find(hireId);
                if (h == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");
                if (h.babysitter_id != babysitterId)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");
                if (h.payment_status != "Paid")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "There is no payment waiting for your confirmation.");

                if (received)
                {
                    h.payment_status = "Confirmed";
                    h.confirmed_at = DateTime.Now;
                }
                else
                {
                    h.payment_status = "Disputed";
                }
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { payment_status = h.payment_status });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Babysitter ke popup ke liye
        // GET /api/Payment/PendingForBabysitter?babysitterId=3
        [HttpGet]
        [Route("PendingForBabysitter")]
        public HttpResponseMessage PendingForBabysitter(int babysitterId)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db);

                var rows = db.Hires
                    .Where(h => h.babysitter_id == babysitterId && h.status == "Completed" && h.payment_status == "Paid")
                    .OrderBy(h => h.paid_at).ToList();

                var list = rows.Select(h => new
                {
                    hire_id = h.hire_id,
                    parent_name = ParentName(h.parent_id),
                    amount = AmountOf(h),
                    method = h.payment_method,
                    reference = h.payment_reference,
                    paid_at = h.paid_at,
                    date = h.date,
                    start = Hm((TimeSpan)h.start_time),
                    end = Hm((TimeSpan)h.end_time)
                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Babysitter ki kamai (agle message ki screen isi se chalegi)
        // GET /api/Payment/Earnings?babysitterId=3
        [HttpGet]
        [Route("Earnings")]
        public HttpResponseMessage Earnings(int babysitterId)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db);

                var jobs = db.Hires
                    .Where(h => h.babysitter_id == babysitterId && h.status == "Completed")
                    .OrderByDescending(h => h.date).ThenByDescending(h => h.start_time)
                    .ToList();

                DateTime now = DateTime.Now;
                DateTime monthStart = new DateTime(now.Year, now.Month, 1);
                DateTime weekStart = now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7));   // somwar se

                decimal received = 0, month = 0, week = 0, awaiting = 0, unpaid = 0;
                foreach (var j in jobs)
                {
                    decimal a = AmountOf(j);
                    string ps = j.payment_status ?? "Unpaid";
                    if (ps == "Confirmed")
                    {
                        received += a;
                        if (j.confirmed_at != null && j.confirmed_at >= monthStart) month += a;
                        if (j.confirmed_at != null && j.confirmed_at >= weekStart) week += a;
                    }
                    else if (ps == "Paid") awaiting += a;
                    else unpaid += a;
                }

                var pids = jobs.Where(j => j.parent_id != null).Select(j => j.parent_id.Value).Distinct().ToList();
                var pnames = db.Parents.Where(p => pids.Contains(p.parent_id)).ToDictionary(p => p.parent_id, p => p.full_name);
                var cids = jobs.Where(j => j.child_id != null).Select(j => j.child_id.Value).Distinct().ToList();
                var cnames = db.Children.Where(c => cids.Contains(c.child_id)).ToDictionary(c => c.child_id, c => c.name);

                var list = jobs.Take(100).Select(j => new
                {
                    hire_id = j.hire_id,
                    date = j.date,
                    start = Hm((TimeSpan)j.start_time),
                    end = Hm((TimeSpan)j.end_time),
                    parent_name = (j.parent_id != null && pnames.ContainsKey(j.parent_id.Value)) ? pnames[j.parent_id.Value] : "Parent",
                    child_name = (j.child_id != null && cnames.ContainsKey(j.child_id.Value)) ? cnames[j.child_id.Value] : "",
                    amount = AmountOf(j),
                    payment_status = j.payment_status ?? "Unpaid",
                    method = j.payment_method,
                    paid_at = j.paid_at,
                    confirmed_at = j.confirmed_at
                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    total_received = received,
                    this_month = month,
                    this_week = week,
                    awaiting_confirmation = awaiting,
                    unpaid = unpaid,
                    jobs_done = jobs.Count,
                    jobs = list
                });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Parent ki dashboard ki yaad dehani
        // GET /api/Payment/ParentSummary?parentId=16
        [HttpGet]
        [Route("ParentSummary")]
        public HttpResponseMessage ParentSummary(int parentId)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db);
                var owners = CryHelper.FamilyOwnerIds(db, parentId);

                var jobs = db.Hires
                    .Where(h => h.status == "Completed" && h.parent_id != null && owners.Contains(h.parent_id.Value))
                    .ToList();

                var toPay = jobs.Where(j => (j.payment_status ?? "Unpaid") == "Unpaid" || j.payment_status == "Disputed").ToList();
                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    unpaid_count = toPay.Count,
                    unpaid_total = toPay.Sum(j => AmountOf(j)),
                    disputed_count = jobs.Count(j => j.payment_status == "Disputed"),
                    awaiting_count = jobs.Count(j => j.payment_status == "Paid"),
                    total_paid = jobs.Where(j => j.payment_status == "Confirmed").Sum(j => AmountOf(j))
                });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }
    }
}