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
    [RoutePrefix("api/Notice")]
    public class NoticeController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        // Kaam: is shakhs ke na-dekhe hue notice. Parent ke liye poori family (owner) ke notice
        // GET /api/Notice/Pending?role=Parent&userId=16
        [HttpGet]
        [Route("Pending")]
        public HttpResponseMessage Pending(string role, int userId)
        {
            try
            {
                if (role != "Parent" && role != "Babysitter")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Unknown role");

                List<int> ids = role == "Parent"
                    ? CryHelper.FamilyOwnerIds(db, userId)
                    : new List<int> { userId };

                var list = db.AppNotices
                    .Where(n => n.role == role && !n.seen && ids.Contains(n.user_id))
                    .OrderBy(n => n.created_at)
                    .Take(10)
                    .Select(n => new { n.notice_id, n.title, n.body, n.created_at, n.hire_id })
                    .ToList();

                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        // Kaam: notice par OK dabane par "dekh liya" likhna, taake dobara na aaye
        // POST /api/Notice/Seen?id=5
        [HttpPost]
        [Route("Seen")]
        public HttpResponseMessage Seen(int id)
        {
            try
            {
                var n = db.AppNotices.Find(id);
                if (n != null && !n.seen) { n.seen = true; db.SaveChanges(); }
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "OK" });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }
    }
}