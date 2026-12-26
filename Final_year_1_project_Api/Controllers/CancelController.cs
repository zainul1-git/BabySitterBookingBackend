using Final_year_1_project_Api.Models;
using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Cors;

namespace Final_year_1_project_Api.Controllers
{
    public class CancelModel
    {
        public int hire_id { get; set; }
        public string role { get; set; }     // "Parent" ya "Babysitter": kaun cancel kar raha hai
        public int user_id { get; set; }
        public string reason { get; set; }
    }

    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Cancel")]
    public class CancelController : ApiController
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

        // Kaam: pakka karna ke cancel karne wala is job ka hissa hai (koi doosri family ya babysitter nahi)
        string CheckActor(Hire h, string role, int userId)
        {
            if (role == "Parent")
            {
                var owners = CryHelper.FamilyOwnerIds(db, userId);
                if (h.parent_id == null || !owners.Contains(h.parent_id.Value)) return "Not allowed";
                return null;
            }
            if (role == "Babysitter")
            {
                if (h.babysitter_id != userId) return "Not allowed";
                return null;
            }
            return "Unknown role";
        }

        // Kaam: cancel dabane se pehle screen ko batana ke fee lagegi ya nahi, aur kitni
        // GET /api/Cancel/Preview?hireId=5&role=Parent&userId=16
        [HttpGet]
        [Route("Preview")]
        public HttpResponseMessage Preview(int hireId, string role, int userId)
        {
            try
            {
                var h = db.Hires.Find(hireId);
                if (h == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");

                string denied = CheckActor(h, role, userId);
                if (denied != null)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, denied);

                if (h.status != "Pending" && h.status != "Accepted")
                    return Request.CreateResponse(HttpStatusCode.OK,
                        new { can_cancel = false, message = "Only upcoming jobs can be cancelled. A job that has started is ended instead." });

                string note;
                decimal fee = CancelPolicy.FeeFor(db, h, out note);
                return Request.CreateResponse(HttpStatusCode.OK,
                    new { can_cancel = true, status = h.status, fee = fee, note = note });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: asli cancel. Wajah zaroori, fee ka record, doosri taraf ko notice
        // POST /api/Cancel/Do   { hire_id, role, user_id, reason }
        //    [HttpPost]
        //    [Route("Do")]
        //    public HttpResponseMessage Do(CancelModel model)
        //    {
        //        try
        //        {
        //            if (model == null)
        //                return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is missing");

        //            // 1) wajah zaroori
        //            string reason = (model.reason ?? "").Trim();
        //            if (reason.Length < 5)
        //                return Request.CreateResponse(HttpStatusCode.BadRequest, "Please write the reason (at least 5 characters).");
        //            if (reason.Length > 300) reason = reason.Substring(0, 300);

        //            // 2) job aur cancel karne wale ki jaanch
        //            var h = db.Hires.Find(model.hire_id);
        //            if (h == null)
        //                return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");

        //            string denied = CheckActor(h, model.role, model.user_id);
        //            if (denied != null)
        //                return Request.CreateResponse(HttpStatusCode.Forbidden, denied);

        //            // 3) sirf aane wali job (dobara cancel ya chalti job ko nahi)
        //            if (h.status != "Pending" && h.status != "Accepted")
        //                return Request.CreateResponse(HttpStatusCode.BadRequest,
        //                    "Only upcoming jobs can be cancelled. A job that has started is ended instead.");

        //            // 4) fee PEHLE nikalo (status badalne se pehle, warna Pending/Accepted ka farq kho jata hai)
        //            string note;
        //            decimal fee = CancelPolicy.FeeFor(db, h, out note);

        //            // 5) job ko Cancelled karo aur wajah likho
        //            h.status = "Cancelled";
        //            h.cancelled_by = model.role;
        //            h.cancel_reason = reason;
        //            h.cancelled_at = DateTime.Now;

        //            int pid = (int)h.parent_id;
        //            int sid = (int)h.babysitter_id;

        //            // 6) fee ka record: cancel karne wala doosri taraf ko dega
        //            if (fee > 0)
        //            {
        //                bool byParent = model.role == "Parent";
        //                db.CancellationFees.Add(new CancellationFee
        //                {
        //                    hire_id = h.hire_id,
        //                    payer_role = byParent ? "Parent" : "Babysitter",
        //                    payer_id = byParent ? pid : sid,
        //                    receiver_role = byParent ? "Babysitter" : "Parent",
        //                    receiver_id = byParent ? sid : pid,
        //                    amount = fee,
        //                    status = "Unpaid",
        //                    created_at = DateTime.Now
        //                });
        //            }

        //            // 7) doosri taraf ko khabar
        //            string parentName = db.Parents.Where(p => p.parent_id == pid).Select(p => p.full_name).FirstOrDefault() ?? "The parent";
        //            string sitterName = db.Babysitters.Where(b => b.babysitter_id == sid).Select(b => b.full_name).FirstOrDefault() ?? "The babysitter";
        //            string when = ((DateTime)h.date).ToString("d MMM", CultureInfo.InvariantCulture) + ", " +
        //                          Hm((TimeSpan)h.start_time) + " to " + Hm((TimeSpan)h.end_time);

        //            if (model.role == "Parent")
        //            {
        //                string body = parentName + " cancelled the booking on " + when + ". Reason: " + reason;
        //                if (fee > 0) body += ". You will receive Rs. " + fee.ToString("0") + " as a cancellation fee.";
        //                JobHelper.AddNotice(db, "Babysitter", sid, "Booking cancelled by the parent", body, h.hire_id);
        //            }
        //            else
        //            {
        //                string body = sitterName + " cannot do your booking on " + when + ". Reason: " + reason;
        //                if (fee > 0) body += ". She owes you Rs. " + fee.ToString("0") + " as a cancellation fee";
        //                body += ". Please book another babysitter.";
        //                JobHelper.AddNotice(db, "Parent", pid, "Babysitter cancelled your booking", body, h.hire_id);
        //            }

        //            db.SaveChanges();
        //            return Request.CreateResponse(HttpStatusCode.OK, new { message = "Cancelled", fee = fee, note = note });
        //        }
        //        catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        //    }
        


        [HttpPost]
        [Route("Do")]
        public HttpResponseMessage Do(CancelModel model)
        {
            try
            {
                if (model == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is missing");

                // 1) wajah zaroori
                string reason = (model.reason ?? "").Trim();
                if (reason.Length < 5)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Please write the reason (at least 5 characters).");
                if (reason.Length > 300) reason = reason.Substring(0, 300);

                // 2) job aur cancel karne wale ki jaanch
                var h = db.Hires.Find(model.hire_id);
                if (h == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");

                string denied = CheckActor(h, model.role, model.user_id);
                if (denied != null)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, denied);

                // 3) sirf aane wali job
                if (h.status != "Pending" && h.status != "Accepted")
                    return Request.CreateResponse(HttpStatusCode.BadRequest,
                        "Only upcoming jobs can be cancelled. A job that has started is ended instead.");

                // 4) asli cancel (fee aur notice ke saath) aur save
                decimal fee = CancelHelper.CancelAndNotify(db, h, model.role, reason, false);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Cancelled", fee = fee });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }
    }
}