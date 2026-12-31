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
    [RoutePrefix("api/VideoCheck")]
    public class VideoCheckController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();
        const int ReplySeconds = 180;      // babysitter ko jawab ke liye
        const int CooldownMinutes = 1;     // agli request tak intezar (testing ke liye 1, asli mein 5 rakhein)
        const int MaxCallMinutes = 30;     // call khud khatam

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        // Kaam: MiroTalk ka seedha join link (room ka naam GUID, koi andaza nahi laga sakta)
        static string RoomUrl(string room, string name)
        {
            return "https://p2p.mirotalk.com/join/" + room + "?name=" + name + "&audio=1&video=1&notify=0&datachannel=1";
        }

        string SitterName(int id)
        {
            return db.Babysitters.Where(b => b.babysitter_id == id).Select(b => b.full_name).FirstOrDefault() ?? "The babysitter";
        }

        // Kaam: purani darkhastein band: jawab na aaya to Expired (parent ko khabar), lambi call Ended
        void ExpireOld()
        {
            DateTime replyCutoff = DateTime.Now.AddSeconds(-ReplySeconds);
            var old = db.VideoChecks.Where(c => c.status == "Requested" && c.requested_at < replyCutoff).ToList();
            foreach (var c in old)
            {
                c.status = "Expired";
                c.answered_at = DateTime.Now;
                JobHelper.AddNotice(db, "Parent", c.parent_id, "Video check not answered",
                    SitterName(c.babysitter_id) + " did not answer your video check request.", c.hire_id);
            }

            DateTime callCutoff = DateTime.Now.AddMinutes(-MaxCallMinutes);
            var stale = db.VideoChecks.Where(c => c.status == "Accepted" && c.answered_at < callCutoff).ToList();
            foreach (var c in stale) { c.status = "Ended"; c.ended_at = DateTime.Now; }

            if (old.Count > 0 || stale.Count > 0) db.SaveChanges();
        }

        // Kaam: parent video check ki darkhast kare
        // POST /api/VideoCheck/Request?hireId=5&parentId=16&purpose=Check   (purpose: Arrival ya Check)
        [HttpPost]
        [Route("Request")]
        public HttpResponseMessage RequestCheck(int hireId, int parentId, string purpose = "Check")
        {
            try
            {
                ExpireOld();
                if (purpose != "Arrival") purpose = "Check";

                var hire = db.Hires.Find(hireId);
                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                if (hire == null || !hire.parent_id.HasValue || !owners.Contains(hire.parent_id.Value))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");
                if (!hire.babysitter_id.HasValue)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This job has no babysitter.");

                bool ok = (hire.status == "Accepted" && hire.arrived_at != null) || hire.status == "InProgress";
                if (!ok)
                    return Request.CreateResponse(HttpStatusCode.BadRequest,
                        "A video check is possible after the babysitter has arrived, or while the job is running.");

                // pehle se khuli darkhast ho to wahi wapas (dobara na banao)
                var open = db.VideoChecks.Where(c => c.hire_id == hireId && (c.status == "Requested" || c.status == "Accepted"))
                             .OrderByDescending(c => c.requested_at).FirstOrDefault();
                if (open != null)
                    return Request.CreateResponse(HttpStatusCode.OK, new { check_id = open.check_id, status = open.status });

                // baar baar tang karne se rok
                var last = db.VideoChecks.Where(c => c.hire_id == hireId).OrderByDescending(c => c.requested_at).FirstOrDefault();
                if (last != null)
                {
                    double minsAgo = (DateTime.Now - last.requested_at).TotalMinutes;
                    if (minsAgo < CooldownMinutes)
                        return Request.CreateResponse(HttpStatusCode.BadRequest,
                            "Please wait a moment before asking for another video check.");
                }

                var check = new VideoCheck
                {
                    hire_id = hireId,
                    parent_id = hire.parent_id.Value,
                    babysitter_id = hire.babysitter_id.Value,
                    purpose = purpose,
                    room_name = "bsvc" + Guid.NewGuid().ToString("N"),
                    status = "Requested",
                    requested_at = DateTime.Now
                };
                db.VideoChecks.Add(check);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { check_id = check.check_id, status = "Requested" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: babysitter ke liye jawab ke muntazir video checks (popup)
        // GET /api/VideoCheck/PendingForBabysitter?babysitterId=3
        [HttpGet]
        [Route("PendingForBabysitter")]
        public HttpResponseMessage PendingForBabysitter(int babysitterId)
        {
            try
            {
                ExpireOld();
                var rows = db.VideoChecks.Where(c => c.babysitter_id == babysitterId && c.status == "Requested").ToList();

                var list = rows.Select(c =>
                {
                    int pid = c.parent_id;
                    string parent = db.Parents.Where(p => p.parent_id == pid).Select(p => p.full_name).FirstOrDefault() ?? "The parent";
                    int left = Math.Max(0, ReplySeconds - (int)(DateTime.Now - c.requested_at).TotalSeconds);
                    return new
                    {
                        check_id = c.check_id,
                        hire_id = c.hire_id,
                        parent_name = parent,
                        purpose = c.purpose,
                        seconds_left = left,
                        join_url = RoomUrl(c.room_name, "Babysitter")     // sirf isi babysitter ko
                    };
                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: babysitter manzoor ya inkaar kare
        // POST /api/VideoCheck/Respond?checkId=2&babysitterId=3&accept=true
        [HttpPost]
        [Route("Respond")]
        public HttpResponseMessage Respond(int checkId, int babysitterId, bool accept)
        {
            try
            {
                ExpireOld();
                var c = db.VideoChecks.Find(checkId);
                if (c == null || c.babysitter_id != babysitterId)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");
                if (c.status != "Requested")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This request is no longer waiting.");

                c.answered_at = DateTime.Now;
                if (!accept)
                {
                    c.status = "Declined";
                    JobHelper.AddNotice(db, "Parent", c.parent_id, "Video check declined",
                        SitterName(babysitterId) + " could not take the video check right now.", c.hire_id);
                    db.SaveChanges();
                    return Request.CreateResponse(HttpStatusCode.OK, new { status = "Declined" });
                }

                c.status = "Accepted";
                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { status = "Accepted", join_url = RoomUrl(c.room_name, "Babysitter") });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: dono taraf ki screen poochti hai "kya halat hai". Parent ko call ka link sirf manzoori ke baad
        // GET /api/VideoCheck/Status?checkId=2&role=Parent&userId=16
        [HttpGet]
        [Route("Status")]
        public HttpResponseMessage Status(int checkId, string role, int userId)
        {
            try
            {
                ExpireOld();
                var c = db.VideoChecks.Find(checkId);
                if (c == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Not found");

                string url = null;
                if (role == "Parent")
                {
                    var owners = CryHelper.FamilyOwnerIds(db, userId);
                    if (!owners.Contains(c.parent_id))
                        return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");
                    if (c.status == "Accepted") url = RoomUrl(c.room_name, "Parent");
                }
                else if (role == "Babysitter")
                {
                    if (c.babysitter_id != userId)
                        return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");
                }
                else return Request.CreateResponse(HttpStatusCode.BadRequest, "Unknown role");

                return Request.CreateResponse(HttpStatusCode.OK, new { status = c.status, join_url = url });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: koi bhi taraf call khatam kare
        // POST /api/VideoCheck/End?checkId=2&role=Parent&userId=16
        [HttpPost]
        [Route("End")]
        public HttpResponseMessage End(int checkId, string role, int userId)
        {
            try
            {
                var c = db.VideoChecks.Find(checkId);
                if (c == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Not found");

                bool mine = role == "Parent" ? CryHelper.FamilyOwnerIds(db, userId).Contains(c.parent_id)
                          : role == "Babysitter" ? c.babysitter_id == userId : false;
                if (!mine)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

                if (c.status == "Requested" || c.status == "Accepted")
                {
                    c.status = "Ended";
                    c.ended_at = DateTime.Now;
                    db.SaveChanges();
                }
                return Request.CreateResponse(HttpStatusCode.OK, new { status = c.status });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }
    }
}