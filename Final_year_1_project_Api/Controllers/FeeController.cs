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
    [RoutePrefix("api/Fee")]
    public class FeeController : ApiController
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

        string NameOf(string role, int id)
        {
            if (role == "Parent")
                return db.Parents.Where(p => p.parent_id == id).Select(p => p.full_name).FirstOrDefault();
            return db.Babysitters.Where(b => b.babysitter_id == id).Select(b => b.full_name).FirstOrDefault();
        }

        // Kaam: kya ye login shakhs is fee ka hissa hai (parent ke liye poori family)
        bool IsParty(string role, int userId, string feeRole, int feeUserId)
        {
            if (role != feeRole) return false;
            if (role == "Parent") return CryHelper.FamilyOwnerIds(db, userId).Contains(feeUserId);
            return userId == feeUserId;
        }

        // Kaam: meri fees ki fehrist: jo mujhe deni hain aur jo mujhe milni hain
        // GET /api/Fee/Mine?role=Parent&userId=16
        [HttpGet]
        [Route("Mine")]
        public HttpResponseMessage Mine(string role, int userId)
        {
            try
            {
                if (role != "Parent" && role != "Babysitter")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Unknown role");

                List<int> ids = role == "Parent" ? CryHelper.FamilyOwnerIds(db, userId) : new List<int> { userId };

                var fees = db.CancellationFees
                    .Where(f => (f.payer_role == role && ids.Contains(f.payer_id)) ||
                                (f.receiver_role == role && ids.Contains(f.receiver_id)))
                    .OrderByDescending(f => f.created_at).Take(100).ToList();

                var hireIds = fees.Select(f => f.hire_id).ToList();
                var hires = db.Hires.Where(h => hireIds.Contains(h.hire_id)).ToList();

                var list = fees.Select(f =>
                {
                    var h = hires.FirstOrDefault(x => x.hire_id == f.hire_id);
                    bool iPay = f.payer_role == role && ids.Contains(f.payer_id);
                    string other = iPay ? NameOf(f.receiver_role, f.receiver_id) : NameOf(f.payer_role, f.payer_id);
                    return new
                    {
                        f.fee_id,
                        f.amount,
                        f.status,
                        f.method,
                        f.reference,
                        f.created_at,
                        f.paid_at,
                        f.confirmed_at,
                        i_pay = iPay,
                        other_name = other,
                        job_date = h != null ? h.date : (DateTime?)null,
                        cancelled_by = h != null ? h.cancelled_by : null,
                        reason = h != null ? h.cancel_reason : null
                    };
                }).ToList();

                decimal owe = list.Where(x => x.i_pay && (x.status == "Unpaid" || x.status == "Disputed")).Sum(x => x.amount);
                decimal toConfirm = list.Where(x => !x.i_pay && x.status == "Paid").Sum(x => x.amount);

                return Request.CreateResponse(HttpStatusCode.OK, new { you_owe = owe, to_confirm = toConfirm, fees = list });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: fee dene wala kahe "maine ada kar di"
        // POST /api/Fee/MarkPaid?feeId=3&role=Parent&userId=16&method=Cash&reference=
        [HttpPost]
        [Route("MarkPaid")]
        public HttpResponseMessage MarkPaid(int feeId, string role, int userId, string method, string reference = "")
        {
            try
            {
                var f = db.CancellationFees.Find(feeId);
                if (f == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Fee not found");

                if (!IsParty(role, userId, f.payer_role, f.payer_id))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Only the person who owes this fee can pay it.");
                if (f.status == "Paid")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Already marked as paid. Waiting for confirmation.");
                if (f.status == "Confirmed")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This fee is already settled.");
                if (!Methods.Contains(method))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Choose Cash, JazzCash, Easypaisa or Bank.");

                reference = (reference ?? "").Trim();
                if (reference.Length > 50) reference = reference.Substring(0, 50);
                if (method != "Cash" && reference.Length == 0)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Enter the transaction reference number.");

                f.status = "Paid";
                f.method = method;
                f.reference = reference.Length == 0 ? null : reference;
                f.paid_at = DateTime.Now;
                f.confirmed_at = null;

                // lene wale ko khabar
                JobHelper.AddNotice(db, f.receiver_role, f.receiver_id, "Cancellation fee paid",
                    (NameOf(f.payer_role, f.payer_id) ?? "Someone") + " says they paid you the cancellation fee of Rs. " +
                    f.amount.ToString("0") + " by " + method + ". Please open Cancellation fees to confirm.", f.hire_id);

                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Payment recorded" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: lene wala kahe "mil gaye" ya "nahi mile"
        // POST /api/Fee/Confirm?feeId=3&role=Babysitter&userId=3&received=true
        [HttpPost]
        [Route("Confirm")]
        public HttpResponseMessage Confirm(int feeId, string role, int userId, bool received)
        {
            try
            {
                var f = db.CancellationFees.Find(feeId);
                if (f == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Fee not found");

                if (!IsParty(role, userId, f.receiver_role, f.receiver_id))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Only the person who should receive this fee can confirm it.");
                if (f.status != "Paid")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "There is no payment waiting for your confirmation.");

                f.status = received ? "Confirmed" : "Disputed";
                if (received) f.confirmed_at = DateTime.Now;

                // dene wale ko jawab
                JobHelper.AddNotice(db, f.payer_role, f.payer_id,
                    received ? "Cancellation fee confirmed" : "Cancellation fee not received",
                    received
                        ? "Your cancellation fee of Rs. " + f.amount.ToString("0") + " was confirmed. Thank you."
                        : "The other side says they did not receive your cancellation fee of Rs. " + f.amount.ToString("0") +
                          ". Please check and record the payment again.",
                    f.hire_id);

                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { status = f.status });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }
    }
}