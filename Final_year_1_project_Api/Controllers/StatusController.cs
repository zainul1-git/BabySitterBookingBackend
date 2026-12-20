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
    [RoutePrefix("api/Status")]
    public class StatusController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        // GET /api/Status/Get?parentId=16
        [HttpGet]
        [Route("Get")]
        public HttpResponseMessage Get(int parentId)
        {
            try
            {
                string mode = CryHelper.EffectiveMode(db, parentId);
                var s = db.ParentStatus.Find(parentId);
                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    mode = mode,
                    until_at = mode == "Available" ? null : (DateTime?)s.until_at
                });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // POST /api/Status/Set?parentId=16&mode=Busy&hours=3

        //[HttpPost]
        //[Route("Set")]
        //public HttpResponseMessage Set(int parentId, string mode, int hours = 3)
        //{
        //    try
        //    {
        //        if (mode != "Available" && mode != "Busy" && mode != "DND")
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "Mode must be Available, Busy or DND");
        //        if (!db.Parents.Any(p => p.parent_id == parentId))
        //            return Request.CreateResponse(HttpStatusCode.NotFound, "Parent not found");

        //        if (hours < 1) hours = 1;
        //        if (hours > 24) hours = 24;      // hamesha ke liye nahi

        //        var s = db.ParentStatus.Find(parentId);
        //        if (s == null)
        //        {
        //            s = new ParentStatu { parent_id = parentId };
        //            db.ParentStatus.Add(s);
        //        }
        //        s.mode = mode;
        //        s.until_at = mode == "Available" ? (DateTime?)null : DateTime.Now.AddHours(hours);
        //        db.SaveChanges();

        //        // kya koi bachha aisa hai jis ke liye ab koi bhi alert lene wala nahi bacha?
        //        bool nobodyLeft = db.Children
        //            .Where(c => c.parent_id == parentId)
        //            .Select(c => c.child_id)
        //            .ToList()
        //            .Any(cid => CryHelper.BuildAlertChain(db, cid).Count == 0);

        //        return Request.CreateResponse(HttpStatusCode.OK, new { mode = s.mode, until_at = s.until_at, nobody_left = nobodyLeft });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
        //    }
        //}



        // POST /api/Status/Set?parentId=16&mode=Busy&minutes=30
        [HttpPost]
        [Route("Set")]
        public HttpResponseMessage Set(int parentId, string mode, int? minutes = null, int? hours = null)
        {
            try
            {
                if (mode != "Available" && mode != "Busy" && mode != "DND")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Mode must be Available, Busy or DND");
                if (!db.Parents.Any(p => p.parent_id == parentId))
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Parent not found");

                int durationMinutes = minutes ?? ((hours ?? 3) * 60);
                if (durationMinutes < 1) durationMinutes = 1;
                if (durationMinutes > 1440) durationMinutes = 1440; // max 24 hours

                var s = db.ParentStatus.Find(parentId);
                if (s == null)
                {
                    s = new ParentStatu { parent_id = parentId };
                    db.ParentStatus.Add(s);
                }

                s.mode = mode;
                s.until_at = mode == "Available" ? (DateTime?)null : DateTime.Now.AddMinutes(durationMinutes);
                db.SaveChanges();

                bool nobodyLeft = db.Children
                    .Where(c => c.parent_id == parentId)
                    .Select(c => c.child_id)
                    .ToList()
                    .Any(cid => CryHelper.BuildAlertChain(db, cid).Count == 0);

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    mode = s.mode,
                    minutes = mode == "Available" ? 0 : durationMinutes,
                    until_at = s.until_at,
                    nobody_left = nobodyLeft
                });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }
    }
}