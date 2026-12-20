using Final_year_1_project_Api.Models;
using Microsoft.Ajax.Utilities;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using System.Web.Http.Cors;

namespace Final_year_1_project_Api.Controllers
{
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Feed")]
    public class FeedController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        // ================= 1. BABYSITTER "Start Feed" dabaye =================
        // POST /api/Feed/StartSession
        // { "child_id": 1, "babysitter_id": 2, "hire_id": 5 }
        [HttpPost]
        [Route("StartSession")]
        public HttpResponseMessage StartSession(StartFeedSessionModel model)
        {
            try
            {
                if (model == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");

                // agar pehle se koi Active session ho isi child ki, to usay pehle Ended kar do
                var existing = db.FeedSessions
                    .Where(s => s.child_id == model.child_id && s.status == "Active")
                    .ToList();
                foreach (var s in existing)
                {
                    s.status = "Ended";
                    s.ended_at = DateTime.Now;
                }

                var session = new FeedSession
                {
                    child_id = model.child_id,
                    babysitter_id = model.babysitter_id,
                    hire_id = model.hire_id,
                    status = "Active",
                    started_at = DateTime.Now
                };

                db.FeedSessions.Add(session);
                db.SaveChanges();


                // 🔥 NEW: har Start Feed = Feed task ki ek completion
                if (model.hire_id.HasValue)
                {
                    var feedTask = JobHelper.EnsureFeedTask(db, model.hire_id.Value);
                    db.TaskLogs.Add(new TaskLog { task_id = feedTask.task_id, completed_at = DateTime.Now });
                    db.SaveChanges();
                }

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Feed session started", session_id = session.session_id });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        // ================= 2. BABYSITTER "End Feed" dabaye =================
        // POST /api/Feed/EndSession?sessionId=5
        [HttpPost]
        [Route("EndSession")]
        public HttpResponseMessage EndSession(int sessionId)
        {
            try
            {
                var session = db.FeedSessions.Find(sessionId);
                if (session == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Session not found");

                session.status = "Ended";
                session.ended_at = DateTime.Now;
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Feed session ended" });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        // ================= 3. MONITOR PHONE ye baar baar poochta rahega =================
        // GET /api/Feed/IsSessionActive?childId=1
        [HttpGet]
        [Route("IsSessionActive")]
        public HttpResponseMessage IsSessionActive(int childId)
        {
            try
            {
                var session = db.FeedSessions
                    .Where(s => s.child_id == childId && s.status == "Active")
                    .OrderByDescending(s => s.started_at)
                    .Select(s => new { s.session_id, s.child_id, s.started_at })
                    .FirstOrDefault();

                if (session == null)
                    return Request.CreateResponse(HttpStatusCode.OK, new { active = false });

                return Request.CreateResponse(HttpStatusCode.OK, new { active = true, session_id = session.session_id });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        // ================= 4. MONITOR PHONE video clip upload karta hai =================
        // POST /api/Feed/UploadClip
        // { "session_id": 5, "child_id": 1, "base64Video": "...." }




        //Base 64 waalaa function

        //[HttpPost]
        //[Route("UploadClip")]
        //public HttpResponseMessage UploadClip(UploadFeedClipModel model)
        //{
        //    try
        //    {
        //        if (model == null || string.IsNullOrEmpty(model.base64Video))
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "No video data");

        //        string base64Data = model.base64Video;
        //        if (base64Data.Contains(","))
        //            base64Data = base64Data.Substring(base64Data.IndexOf(",") + 1);

        //        byte[] videoBytes = Convert.FromBase64String(base64Data);

        //        string fileName = $"{Guid.NewGuid()}.mp4";
        //        string folderPath = HttpContext.Current.Server.MapPath("~/Videos");

        //        if (!Directory.Exists(folderPath))
        //            Directory.CreateDirectory(folderPath);

        //        string filePath = Path.Combine(folderPath, fileName);
        //        File.WriteAllBytes(filePath, videoBytes);

        //        var clip = new FeedClip
        //        {
        //            session_id = model.session_id,
        //            child_id = model.child_id,
        //            video_filename = fileName,
        //            recorded_at = DateTime.Now
        //        };

        //        db.FeedClips.Add(clip);
        //        db.SaveChanges();

        //        return Request.CreateResponse(HttpStatusCode.OK, new { message = "Clip uploaded", fileName = fileName });
        //    }
        //    catch (Exception ex)
        //    {
        //        var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
        //    }
        //}




        // 2nd API UploadClip Multipart wala ha


        //[HttpPost]
        //[Route("UploadClip")]
        //public async Task<HttpResponseMessage> UploadClip()
        //{
        //    try
        //    {
        //        if (!Request.Content.IsMimeMultipartContent())
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "Expected multipart/form-data content");

        //        var provider = new MultipartMemoryStreamProvider();
        //        await Request.Content.ReadAsMultipartAsync(provider);

        //        int sessionId = 0;
        //        int childId = 0;
        //        byte[] videoBytes = null;

        //        foreach (var content in provider.Contents)
        //        {
        //            var name = content.Headers.ContentDisposition.Name?.Trim('"');

        //            if (name == "session_id")
        //            {
        //                int.TryParse(await content.ReadAsStringAsync(), out sessionId);
        //            }
        //            else if (name == "child_id")
        //            {
        //                int.TryParse(await content.ReadAsStringAsync(), out childId);
        //            }
        //            else if (name == "file")
        //            {
        //                videoBytes = await content.ReadAsByteArrayAsync();
        //            }
        //        }

        //        if (videoBytes == null || videoBytes.Length == 0)
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "No video file received");

        //        if (sessionId == 0 || childId == 0)
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "Missing session_id or child_id");

        //        string fileName = $"{Guid.NewGuid()}.mp4";
        //        string folderPath = HttpContext.Current.Server.MapPath("~/Videos");

        //        if (!Directory.Exists(folderPath))
        //            Directory.CreateDirectory(folderPath);

        //        string filePath = Path.Combine(folderPath, fileName);
        //        File.WriteAllBytes(filePath, videoBytes);

        //        var clip = new FeedClip
        //        {
        //            session_id = sessionId,
        //            child_id = childId,
        //            video_filename = fileName,
        //            recorded_at = DateTime.Now
        //        };

        //        db.FeedClips.Add(clip);
        //        db.SaveChanges();

        //        return Request.CreateResponse(HttpStatusCode.OK, new { message = "Clip uploaded", fileName = fileName });
        //    }
        //    catch (Exception ex)
        //    {
        //        // 🔥 NEW: poori tarah andar tak jaa kar asal error message nikalta hai
        //        var msg = ex.Message;
        //        var inner = ex.InnerException;
        //        while (inner != null)
        //        {
        //            msg = inner.Message;
        //            inner = inner.InnerException;
        //        }
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
        //    }
        //}













        //3rd FUNCTION ye b Multipart wala


        //[HttpPost]
        //[Route("UploadClip")]
        //public async Task<HttpResponseMessage> UploadClip()
        //{
        //    try
        //    {
        //        if (!Request.Content.IsMimeMultipartContent())
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "Expected multipart/form-data content");

        //        string folderPath = HttpContext.Current.Server.MapPath("~/Videos");
        //        if (!Directory.Exists(folderPath))
        //            Directory.CreateDirectory(folderPath);

        //        // 🔥 Memory ki bajaye Disk Provider use karein taake size ki limit ka masla na ho
        //        var provider = new MultipartFormDataStreamProvider(folderPath);
        //        await Request.Content.ReadAsMultipartAsync(provider);

        //        int sessionId = 0;
        //        int childId = 0;

        //        // Form data fields read karein
        //        int.TryParse(provider.FormData["session_id"], out sessionId);
        //        int.TryParse(provider.FormData["child_id"], out childId);

        //        if (sessionId == 0 || childId == 0)
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "Missing session_id or child_id");

        //        // Uploaded file ko pakrein
        //        var file = provider.FileData.FirstOrDefault();
        //        if (file == null)
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "No video file received");

        //        // Original file ka temp path jo provider ne banaya hai
        //        var originalFileName = file.LocalFileName;
        //        string newFileName = $"{Guid.NewGuid()}.mp4";
        //        string finalPath = Path.Combine(folderPath, newFileName);

        //        // File ko rename karke proper .mp4 bana dein
        //        if (File.Exists(finalPath))
        //            File.Delete(finalPath);
        //        File.Move(originalFileName, finalPath);

        //        // Database mein entry save karein
        //        var clip = new FeedClip
        //        {
        //            session_id = sessionId,
        //            child_id = childId,
        //            video_filename = newFileName,
        //            recorded_at = DateTime.Now
        //        };

        //        db.FeedClips.Add(clip);
        //        db.SaveChanges();

        //        return Request.CreateResponse(HttpStatusCode.OK, new { message = "Clip uploaded", fileName = newFileName });
        //    }
        //    catch (Exception ex)
        //    {
        //        var msg = ex.Message;
        //        var inner = ex.InnerException;
        //        while (inner != null)
        //        {
        //            msg = inner.Message;
        //            inner = inner.InnerException;
        //        }
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
        //    }
        //}









        // 4rth Function Query String walaaaa

        //[HttpPost]
        //[Route("UploadClip")]
        //public async Task<HttpResponseMessage> UploadClip()
        //{
        //    try
        //    {
        //        string folderPath = HttpContext.Current.Server.MapPath("~/Videos");
        //        if (!Directory.Exists(folderPath))
        //            Directory.CreateDirectory(folderPath);

        //        var provider = new MultipartFormDataStreamProvider(folderPath);
        //        await Request.Content.ReadAsMultipartAsync(provider);

        //        int sessionId = 0;
        //        int childId = 0;

        //        // 1. Pehle Query String se check karein (agar wahan se aayi hon)
        //        var query = Request.RequestUri.ParseQueryString();
        //        int.TryParse(query["session_id"], out sessionId);
        //        int.TryParse(query["child_id"], out childId);

        //        // 2. Agar Query mein nahi mili, toh FormData se check karein
        //        if (sessionId == 0 && provider.FormData["session_id"] != null)
        //            int.TryParse(provider.FormData["session_id"], out sessionId);

        //        if (childId == 0 && provider.FormData["child_id"] != null)
        //            int.TryParse(provider.FormData["child_id"], out childId);

        //        // Agar phir bhi na milein toh error return karein
        //        if (sessionId == 0 || childId == 0)
        //        {
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "Missing session_id or child_id");
        //        }

        //        var file = provider.FileData.FirstOrDefault();
        //        if (file == null)
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "No video file received");

        //        var originalFileName = file.LocalFileName;
        //        string newFileName = $"{Guid.NewGuid()}.mp4";
        //        string finalPath = Path.Combine(folderPath, newFileName);

        //        if (File.Exists(finalPath))
        //            File.Delete(finalPath);
        //        File.Move(originalFileName, finalPath);

        //        var clip = new FeedClip
        //        {
        //            session_id = sessionId,
        //            child_id = childId,
        //            video_filename = newFileName,
        //            recorded_at = DateTime.Now
        //        };

        //        db.FeedClips.Add(clip);
        //        db.SaveChanges();

        //        return Request.CreateResponse(HttpStatusCode.OK, new { message = "Clip uploaded", fileName = newFileName });
        //    }
        //    catch (Exception ex)
        //    {
        //        var msg = ex.Message;
        //        var inner = ex.InnerException;
        //        while (inner != null)
        //        {
        //            msg = inner.Message;
        //            inner = inner.InnerException;
        //        }
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
        //    }
        //}


        // ye claude ne dia ha

        //[HttpPost]
        //[Route("UploadClip")]
        //public async Task<HttpResponseMessage> UploadClip()
        //{
        //    try
        //    {
        //        // 🔥 FIX: query string manually parse karte hain, formal [FromUri] parameters
        //        // ki bajaye — taake Web API content-reading ke sath conflict na kare
        //        var query = Request.RequestUri.ParseQueryString();
        //        int sessionId = int.Parse(query["session_id"] ?? "0");
        //        int childId = int.Parse(query["child_id"] ?? "0");

        //        if (sessionId == 0 || childId == 0)
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "Missing session_id or child_id");

        //        if (!Request.Content.IsMimeMultipartContent())
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "Expected multipart/form-data content");

        //        string folderPath = HttpContext.Current.Server.MapPath("~/Videos");
        //        if (!Directory.Exists(folderPath))
        //            Directory.CreateDirectory(folderPath);

        //        var provider = new MultipartFormDataStreamProvider(folderPath);
        //        await Request.Content.ReadAsMultipartAsync(provider);

        //        var file = provider.FileData.FirstOrDefault();
        //        if (file == null)
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "No video file received");

        //        var originalFileName = file.LocalFileName;
        //        string newFileName = $"{Guid.NewGuid()}.mp4";
        //        string finalPath = Path.Combine(folderPath, newFileName);

        //        if (File.Exists(finalPath))
        //            File.Delete(finalPath);
        //        File.Move(originalFileName, finalPath);

        //        var clip = new FeedClip
        //        {
        //            session_id = sessionId,
        //            child_id = childId,
        //            video_filename = newFileName,
        //            recorded_at = DateTime.Now
        //        };

        //        db.FeedClips.Add(clip);
        //        db.SaveChanges();

        //        return Request.CreateResponse(HttpStatusCode.OK, new { message = "Clip uploaded", fileName = newFileName });
        //    }
        //    catch (Exception ex)
        //    {
        //        var msg = ex.Message;
        //        var inner = ex.InnerException;
        //        while (inner != null)
        //        {
        //            msg = inner.Message;
        //            inner = inner.InnerException;
        //        }
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
        //    }
        //}




        // is waaly se clips send ho rahy base 64 hai ye


        //[HttpPost]
        //[Route("UploadClip")]
        //public HttpResponseMessage UploadClip(UploadFeedClipModel model)
        //{
        //    try
        //    {
        //        if (model == null || string.IsNullOrEmpty(model.base64Video))
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "No video data");

        //        string base64Data = model.base64Video;
        //        if (base64Data.Contains(","))
        //            base64Data = base64Data.Substring(base64Data.IndexOf(",") + 1);

        //        byte[] videoBytes = Convert.FromBase64String(base64Data);

        //        string fileName = $"{Guid.NewGuid()}.mp4";
        //        string folderPath = HttpContext.Current.Server.MapPath("~/Videos");

        //        if (!Directory.Exists(folderPath))
        //            Directory.CreateDirectory(folderPath);

        //        string filePath = Path.Combine(folderPath, fileName);
        //        File.WriteAllBytes(filePath, videoBytes);

        //        var clip = new FeedClip
        //        {
        //            session_id = model.session_id,
        //            child_id = model.child_id,
        //            video_filename = fileName,
        //            recorded_at = DateTime.Now
        //        };

        //        db.FeedClips.Add(clip);
        //        db.SaveChanges();

        //        return Request.CreateResponse(HttpStatusCode.OK, new { message = "Clip uploaded", fileName = fileName });
        //    }
        //    catch (Exception ex)
        //    {
        //        var msg = ex.Message;
        //        var inner = ex.InnerException;
        //        while (inner != null)
        //        {
        //            msg = inner.Message;
        //            inner = inner.InnerException;
        //        }
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
        //    }
        //}



        // final Multipart version
        [HttpPost]
        [Route("UploadClip")]
        public async Task<HttpResponseMessage> UploadClip()
        {
            try
            {
                // 🔥 Query string manually parse karte hain — [FromUri] formal parameters
                // use karne se multipart content-reading ke sath conflict hota hai
                var query = Request.RequestUri.ParseQueryString();
                int sessionId = int.Parse(query["session_id"] ?? "0");
                int childId = int.Parse(query["child_id"] ?? "0");

                if (sessionId == 0 || childId == 0)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Missing session_id or child_id");

                if (!Request.Content.IsMimeMultipartContent())
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Expected multipart/form-data content");

                string folderPath = HttpContext.Current.Server.MapPath("~/Videos");
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                var provider = new MultipartFormDataStreamProvider(folderPath);
                await Request.Content.ReadAsMultipartAsync(provider);

                var file = provider.FileData.FirstOrDefault();
                if (file == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "No video file received");

                var originalFileName = file.LocalFileName;
                string newFileName = $"{Guid.NewGuid()}.mp4";
                string finalPath = Path.Combine(folderPath, newFileName);

                if (File.Exists(finalPath))
                    File.Delete(finalPath);
                File.Move(originalFileName, finalPath);

                var clip = new FeedClip
                {
                    session_id = sessionId,
                    child_id = childId,
                    video_filename = newFileName,
                    recorded_at = DateTime.Now
                };

                db.FeedClips.Add(clip);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Clip uploaded", fileName = newFileName });
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                var inner = ex.InnerException;
                while (inner != null)
                {
                    msg = inner.Message;
                    inner = inner.InnerException;
                }
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }






        // Parent ek clip delete kare: file bhi hatao, DB row bhi
        // POST /api/Feed/DeleteClip?clipId=5&parentId=16
        [HttpPost]
        [Route("DeleteClip")]
        public HttpResponseMessage DeleteClip(int clipId, int parentId)
        {
            try
            {
                var clip = db.FeedClips.Find(clipId);
                if (clip == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Clip not found");

                // Sirf wahi parent delete kar sake jiska ye child hai

                //bool isOwner = db.Children.Any(c => c.child_id == clip.child_id && c.parent_id == parentId);



                //bool isOwner = CryHelper.CanAccessChild(db, parentId, clip.child_id);    //LINKED PARTNER B DELETE B KAR SAKY

                bool isOwner = CryHelper.CanManageChild(db, parentId, clip.child_id);

                //Do jagah CanAccessChild ko CanManageChild karna zaroori hai  Warna rishtedar bhi hire kar lega:




                if (!isOwner)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

                string filePath = Path.Combine(HttpContext.Current.Server.MapPath("~/Videos"), clip.video_filename);
                if (File.Exists(filePath))
                    File.Delete(filePath);

                db.FeedClips.Remove(clip);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Clip deleted" });
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                var inner = ex.InnerException;
                while (inner != null)
                {
                    msg = inner.Message;
                    inner = inner.InnerException;
                }
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }



        // ================= 5. PARENT clips ki list dekhe =================
        // GET /api/Feed/GetClips?childId=1
        [HttpGet]
        [Route("GetClips")]
        public HttpResponseMessage GetClips(int childId)
        {
            try
            {
                var clips = db.FeedClips
                    .Where(c => c.child_id == childId)
                    .OrderByDescending(c => c.recorded_at)
                    .Select(c => new
                    {
                        c.clip_id,
                        c.session_id,
                        c.video_filename,
                        c.recorded_at
                    })
                    .ToList();

                return Request.CreateResponse(HttpStatusCode.OK, clips);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }
    }

    // ================= Helper models — Models/FeedModels.cs mein daal dein =================
    //public class StartFeedSessionModel
    //{
    //    public int child_id { get; set; }
    //    public int babysitter_id { get; set; }
    //    public int? hire_id { get; set; }
    //}

    //public class UploadFeedClipModel
    //{
    //    public int session_id { get; set; }
    //    public int child_id { get; set; }
    //    public string base64Video { get; set; }
    //}
}