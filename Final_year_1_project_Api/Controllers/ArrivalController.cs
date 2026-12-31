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
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Arrival")]
    public class ArrivalController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();
        const int WindowMinutes = 60;   // job shuru hone se itne minute pehle se "arrived" dab sakti hai

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        static string Hm(DateTime t) { return t.ToString("h:mm tt", CultureInfo.InvariantCulture); }
        static DateTime StartOf(Hire h) { return ((DateTime)h.date).Date + (TimeSpan)h.start_time; }
        static DateTime EndOf(Hire h) { return ((DateTime)h.date).Date + (TimeSpan)h.end_time; }

        // Kaam: babysitter ke "I have arrived" button ki halat (dab sakti hai ya nahi, aur wajah)
        // GET /api/Arrival/State?hireId=5&babysitterId=3
        [HttpGet]
        [Route("State")]
        public HttpResponseMessage State(int hireId, int babysitterId)
        {
            try
            {
                var h = db.Hires.Find(hireId);
                if (h == null || h.babysitter_id != babysitterId)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");
                if (h.status != "Accepted")
                    return Request.CreateResponse(HttpStatusCode.OK, new { applies = false });

                if (h.arrived_at != null)
                    return Request.CreateResponse(HttpStatusCode.OK,
                        new { applies = true, arrived = true, arrived_at = Hm((DateTime)h.arrived_at), can_mark = false, message = (string)null });

                DateTime opens = StartOf(h).AddMinutes(-WindowMinutes);
                if (DateTime.Now < opens)
                    return Request.CreateResponse(HttpStatusCode.OK, new
                    {
                        applies = true,
                        arrived = false,
                        can_mark = false,
                        arrived_at = (string)null,
                        message = "You can mark your arrival from " + opens.ToString("d MMM, h:mm tt", CultureInfo.InvariantCulture)
                    });
                if (DateTime.Now > EndOf(h))
                    return Request.CreateResponse(HttpStatusCode.OK,
                        new { applies = true, arrived = false, can_mark = false, arrived_at = (string)null, message = "This booking time is over." });

                return Request.CreateResponse(HttpStatusCode.OK,
                    new { applies = true, arrived = false, can_mark = true, arrived_at = (string)null, message = (string)null });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: babysitter ghar pohanch kar "arrived" dabaye
        // POST /api/Arrival/Mark?hireId=5&babysitterId=3
        [HttpPost]
        [Route("Mark")]
        public HttpResponseMessage Mark(int hireId, int babysitterId)
        {
            try
            {
                var h = db.Hires.Find(hireId);
                if (h == null || h.babysitter_id != babysitterId)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");
                if (h.status != "Accepted")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Arrival can be marked only for an accepted upcoming job.");
                if (h.arrived_at != null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "You have already marked your arrival.");

                DateTime opens = StartOf(h).AddMinutes(-WindowMinutes);
                if (DateTime.Now < opens)
                    return Request.CreateResponse(HttpStatusCode.BadRequest,
                        "Too early. You can mark your arrival from " + opens.ToString("d MMM, h:mm tt", CultureInfo.InvariantCulture) + ".");
                if (DateTime.Now > EndOf(h))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This booking time is over.");

                h.arrived_at = DateTime.Now;
                h.arrived_by = "Babysitter";
                h.arrival_seen = false;      // parent ko popup dikhana hai
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { arrived_at = Hm((DateTime)h.arrived_at) });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: babysitter button dabana bhool gayi to parent khud kahe "wo aa gayi hai"
        // POST /api/Arrival/Confirm?hireId=5&parentId=16
        [HttpPost]
        [Route("Confirm")]
        public HttpResponseMessage Confirm(int hireId, int parentId)
        {
            try
            {
                var h = db.Hires.Find(hireId);
                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                if (h == null || !h.parent_id.HasValue || !owners.Contains(h.parent_id.Value))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");
                if (h.status != "Accepted")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Only an accepted upcoming job can be confirmed.");
                if (h.arrived_at != null)
                    return Request.CreateResponse(HttpStatusCode.OK, new { message = "Already arrived" });

                h.arrived_at = DateTime.Now;
                h.arrived_by = "Parent";
                h.arrival_seen = true;
                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Confirmed" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: parent ke liye popup: wo jobs jin mein babysitter pohanch gayi aur parent ne abhi dekha nahi
        // GET /api/Arrival/PendingForParent?parentId=16
        [HttpGet]
        [Route("PendingForParent")]
        public HttpResponseMessage PendingForParent(int parentId)
        {
            try
            {
                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                var rows = db.Hires.Where(h => h.status == "Accepted" && h.arrived_at != null &&
                                               h.arrived_by == "Babysitter" && !h.arrival_seen &&
                                               h.parent_id != null && owners.Contains(h.parent_id.Value)).ToList();
                var names = JobHelper.ChildNamesMap(db, rows.Select(r => r.hire_id).ToList());

                var list = rows.Select(h =>
                {
                    int? sid = h.babysitter_id;
                    string sitter = db.Babysitters.Where(b => b.babysitter_id == sid).Select(b => b.full_name).FirstOrDefault();
                    return new
                    {
                        hire_id = h.hire_id,
                        babysitter_name = sitter ?? "The babysitter",
                        date = ((DateTime)h.date).ToString("d MMM", CultureInfo.InvariantCulture),
                        start = Hm(DateTime.Today + (TimeSpan)h.start_time),
                        end = Hm(DateTime.Today + (TimeSpan)h.end_time),
                        arrived_at = Hm((DateTime)h.arrived_at),
                        children = names.ContainsKey(h.hire_id) ? names[h.hire_id] : ""
                    };
                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: parent ne popup dekh liya (dobara na aaye)
        // POST /api/Arrival/Seen?hireId=5&parentId=16
        [HttpPost]
        [Route("Seen")]
        public HttpResponseMessage Seen(int hireId, int parentId)
        {
            try
            {
                var h = db.Hires.Find(hireId);
                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                if (h != null && h.parent_id.HasValue && owners.Contains(h.parent_id.Value) && !h.arrival_seen)
                {
                    h.arrival_seen = true;
                    db.SaveChanges();
                }
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "OK" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }
    }
}