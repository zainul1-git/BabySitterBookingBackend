using Final_year_1_project_Api.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using System.Web.Http.Cors;

namespace Final_year_1_project_Api.Controllers
{
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Calming")]
    public class CalmingController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        static string Folder()
        {
            string f = HttpContext.Current.Server.MapPath("~/Calming");
            if (!Directory.Exists(f)) Directory.CreateDirectory(f);
            return f;
        }

        // Parent apni comfort video upload kare (multipart, field "file")
        // POST /api/Calming/Upload?parentId=16
        [HttpPost]
        [Route("Upload")]
        public async Task<HttpResponseMessage> Upload()
        {
            try
            {
                var query = Request.RequestUri.ParseQueryString();
                int parentId;
                int.TryParse(query["parentId"], out parentId);

                if (parentId == 0 || !db.Parents.Any(p => p.parent_id == parentId))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Parent not found");
                if (!Request.Content.IsMimeMultipartContent())
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Expected multipart/form-data");

                string folder = Folder();
                var provider = new MultipartFormDataStreamProvider(folder);
                await Request.Content.ReadAsMultipartAsync(provider);

                var file = provider.FileData.FirstOrDefault();
                if (file == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "No video received");

                string newName = Guid.NewGuid().ToString("N") + ".mp4";
                File.Move(file.LocalFileName, Path.Combine(folder, newName));

                var row = db.CalmingVideos.Find(parentId);
                if (row != null)
                {
                    string old = Path.Combine(folder, row.video_filename);
                    if (File.Exists(old)) File.Delete(old);
                    row.video_filename = newName;
                    row.uploaded_at = DateTime.Now;
                }
                else
                {
                    db.CalmingVideos.Add(new CalmingVideo { parent_id = parentId, video_filename = newName, uploaded_at = DateTime.Now });
                }
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { filename = newName });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // GET /api/Calming/Info?parentId=16
        [HttpGet]
        [Route("Info")]
        public HttpResponseMessage Info(int parentId)
        {
            try
            {
                var row = db.CalmingVideos.Find(parentId);
                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    has_video = row != null,
                    filename = row != null ? row.video_filename : null,
                    uploaded_at = row != null ? (DateTime?)row.uploaded_at : null
                });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // Baby phone: is bachay ke liye kaunsi video chalani hai (maalik ki, warna linked parent ki)
        // GET /api/Calming/ForChild?childId=8
        [HttpGet]
        [Route("ForChild")]
        public HttpResponseMessage ForChild(int childId)
        {
            try
            {
                int? owner = db.Children.Where(c => c.child_id == childId).Select(c => c.parent_id).FirstOrDefault();
                if (owner == null)
                    return Request.CreateResponse(HttpStatusCode.OK, new { filename = (string)null });

                var ids = new List<int> { owner.Value };
                ids.AddRange(db.ParentLinks.Where(l => l.parent_id == owner.Value).OrderBy(l => l.link_id).Select(l => l.partner_id));

                foreach (int id in ids)
                {
                    var row = db.CalmingVideos.Find(id);
                    if (row != null)
                        return Request.CreateResponse(HttpStatusCode.OK, new { filename = row.video_filename });
                }
                return Request.CreateResponse(HttpStatusCode.OK, new { filename = (string)null });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // POST /api/Calming/Remove?parentId=16
        [HttpPost]
        [Route("Remove")]
        public HttpResponseMessage Remove(int parentId)
        {
            try
            {
                var row = db.CalmingVideos.Find(parentId);
                if (row != null)
                {
                    string path = Path.Combine(Folder(), row.video_filename);
                    if (File.Exists(path)) File.Delete(path);
                    db.CalmingVideos.Remove(row);
                    db.SaveChanges();
                }
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Removed" });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }
    }
}