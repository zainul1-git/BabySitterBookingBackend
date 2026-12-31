//using Final_year_1_project_Api.Models;
//using System;
//using System.Linq;
//using System.Net;
//using System.Net.Http;
//using System.Web.Http;
//using System.Web.Http.Cors;

//namespace Final_year_1_project_Api.Controllers
//{
//    [EnableCors(origins: "*", headers: "*", methods: "*")]
//    [RoutePrefix("api/Task")]
//    public class TaskController : ApiController
//    {
//        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

//        // Job ke saare tasks, count aur aakhri dafa ka time (babysitter aur parent dono use karte hain)
//        // GET /api/Task/GetJobTasks?hireId=7
//        [HttpGet]
//        [Route("GetJobTasks")]
//        public HttpResponseMessage GetJobTasks(int hireId)
//        {
//            try
//            {
//                JobHelper.CloseExpiredJobs(db);

//                var hire = db.Hires.Find(hireId);
//                if (hire == null)
//                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");

//                if (hire.status == "Accepted" || hire.status == "InProgress" || hire.status == "Completed")
//                    JobHelper.EnsureFeedTask(db, hireId);

//                var kids = (from x in db.HireChilds
//                            join c in db.Children on x.child_id equals c.child_id
//                            where x.hire_id == hireId
//                            select new { c.child_id, c.name }).ToList();

//                var tasks = db.JobTasks
//                    .Where(t => t.hire_id == hireId)
//                    .Select(t => new
//                    {
//                        t.task_id,
//                        t.task_name,
//                        done_count = db.TaskLogs.Count(l => l.task_id == t.task_id),
//                        last_done_at = db.TaskLogs.Where(l => l.task_id == t.task_id)
//                                                  .Max(l => (DateTime?)l.completed_at)
//                    })
//                    .ToList()
//                    .OrderBy(t => t.task_name == "Feed" ? 0 : 1)
//                    .ThenBy(t => t.task_id)
//                    .ToList();

//                return Request.CreateResponse(HttpStatusCode.OK, new
//                {
//                    hire_id = hireId,
//                    status = hire.status,
//                    child_id = hire.child_id,
//                    tasks = tasks,
//                    children = kids,
//                });
//            }
//            catch (Exception ex)
//            {
//                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
//                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
//            }
//        }

//        // Babysitter ne task ek dafa kiya: ek completion add
//        // POST /api/Task/MarkDone?taskId=5
//        [HttpPost]
//        [Route("MarkDone")]
//        public HttpResponseMessage MarkDone(int taskId)
//        {
//            try
//            {
//                JobHelper.CloseExpiredJobs(db);

//                var task = db.JobTasks.Find(taskId);
//                if (task == null)
//                    return Request.CreateResponse(HttpStatusCode.NotFound, "Task not found");

//                if (task.task_name == "Feed")
//                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Feed is counted automatically when you tap Start Feed");

//                var hire = db.Hires.Find(task.hire_id);
//                if (hire == null || hire.status != "InProgress")
//                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Tasks can only be marked while the job is in progress");

//                db.TaskLogs.Add(new TaskLog { task_id = taskId, completed_at = DateTime.Now });
//                db.SaveChanges();

//                int count = db.TaskLogs.Count(l => l.task_id == taskId);
//                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Task marked done", done_count = count });
//            }
//            catch (Exception ex)
//            {
//                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
//                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
//            }
//        }

//        // Galti se Done daba diya to aakhri completion wapas
//        // POST /api/Task/UndoLast?taskId=5
//        [HttpPost]
//        [Route("UndoLast")]
//        public HttpResponseMessage UndoLast(int taskId)
//        {
//            try
//            {
//                JobHelper.CloseExpiredJobs(db);

//                var task = db.JobTasks.Find(taskId);
//                if (task == null)
//                    return Request.CreateResponse(HttpStatusCode.NotFound, "Task not found");

//                if (task.task_name == "Feed")
//                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Feed count cannot be undone");

//                var hire = db.Hires.Find(task.hire_id);
//                if (hire == null || hire.status != "InProgress")
//                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Tasks can only be changed while the job is in progress");

//                var last = db.TaskLogs
//                    .Where(l => l.task_id == taskId)
//                    .OrderByDescending(l => l.completed_at)
//                    .ThenByDescending(l => l.log_id)
//                    .FirstOrDefault();

//                if (last == null)
//                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Nothing to undo");

//                db.TaskLogs.Remove(last);
//                db.SaveChanges();

//                int count = db.TaskLogs.Count(l => l.task_id == taskId);
//                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Undone", done_count = count });
//            }
//            catch (Exception ex)
//            {
//                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
//                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
//            }
//        }
//    }
//}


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
    public class AddTaskModel
    {
        public int hire_id { get; set; }
        public int parent_id { get; set; }
        public string name { get; set; }
    }

    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Task")]
    public class TaskController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();
        const int MaxTasks = 15;

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        // Kaam: photos ka folder (na ho to bana do)
        static string PhotoFolder()
        {
            string f = HttpContext.Current.Server.MapPath("~/TaskPhotos");
            if (!Directory.Exists(f)) Directory.CreateDirectory(f);
            return f;
        }

        // Kaam: photo ki file mita dena (file na ho to koi masla nahi)
        static void DeletePhotoFile(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            try
            {
                string p = Path.Combine(PhotoFolder(), name);
                if (File.Exists(p)) File.Delete(p);
            }
            catch { }
        }

        // Kaam: kya ye parent (ya uski family) is job ka hissa hai
        bool ParentOwns(Hire hire, int parentId)
        {
            var owners = CryHelper.FamilyOwnerIds(db, parentId);
            return hire.parent_id.HasValue && owners.Contains(hire.parent_id.Value);
        }

        // Kaam: job ke saare tasks, ginti, aakhri waqt, aur har completion ki photo (babysitter aur parent dono use karte hain)
        // GET /api/Task/GetJobTasks?hireId=7
        [HttpGet]
        [Route("GetJobTasks")]
        public HttpResponseMessage GetJobTasks(int hireId)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db);

                var hire = db.Hires.Find(hireId);
                if (hire == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");

                if (hire.status == "Accepted" || hire.status == "InProgress" || hire.status == "Completed")
                    JobHelper.EnsureFeedTask(db, hireId);

                // chhoti alag queries, baqi memory mein
                var tasks = db.JobTasks.Where(t => t.hire_id == hireId).ToList();
                var taskIds = tasks.Select(t => t.task_id).ToList();
                var logs = db.TaskLogs.Where(l => taskIds.Contains(l.task_id)).OrderBy(l => l.completed_at).ToList();

                var kids = (from x in db.HireChilds
                            join c in db.Children on x.child_id equals c.child_id
                            where x.hire_id == hireId
                            select new { c.child_id, c.name }).ToList();

                var list = tasks
                    .OrderBy(t => t.task_name == "Feed" ? 0 : 1)
                    .ThenBy(t => t.task_id)
                    .Select(t =>
                    {
                        var mine = logs.Where(l => l.task_id == t.task_id).ToList();
                        // Feed ki completions ginti ke liye hain, un ki photo nahi hoti
                        var shown = t.task_name == "Feed" ? new List<TaskLog>() : mine;
                        return new
                        {
                            t.task_id,
                            t.task_name,
                            added_later = t.added_later,
                            done_count = mine.Count,
                            last_done_at = mine.Count == 0 ? (DateTime?)null : mine.Max(l => l.completed_at),
                            logs = shown.Select(l => new { l.log_id, l.completed_at, l.photo, l.photo_removed }).ToList()
                        };
                    }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    hire_id = hireId,
                    status = hire.status,
                    child_id = hire.child_id,
                    children = kids,
                    tasks = list
                });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: babysitter ne task ek dafa kiya (bina photo ke)
        // POST /api/Task/MarkDone?taskId=5&babysitterId=3
        [HttpPost]
        [Route("MarkDone")]
        public HttpResponseMessage MarkDone(int taskId, int babysitterId)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db);

                var task = db.JobTasks.Find(taskId);
                if (task == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Task not found");
                if (task.task_name == "Feed")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Feed is counted automatically when you tap Start Feed");

                var hire = db.Hires.Find(task.hire_id);
                if (hire == null || hire.babysitter_id != babysitterId)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "This is not your job.");
                if (hire.status != "InProgress")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Tasks can only be marked while the job is in progress");

                db.TaskLogs.Add(new TaskLog { task_id = taskId, completed_at = DateTime.Now, photo_removed = false });
                db.SaveChanges();

                int count = db.TaskLogs.Count(l => l.task_id == taskId);
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Task marked done", done_count = count });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: task ek dafa kiya, saath mein photo (multipart, field "file").
        // Query string haath se parse hoti hai ([FromUri] multipart ke saath takrata hai)
        // POST /api/Task/DoneWithPhoto?taskId=5&babysitterId=3
        [HttpPost]
        [Route("DoneWithPhoto")]
        public async Task<HttpResponseMessage> DoneWithPhoto()
        {
            try
            {
                var query = Request.RequestUri.ParseQueryString();
                int taskId, babysitterId;
                int.TryParse(query["taskId"], out taskId);
                int.TryParse(query["babysitterId"], out babysitterId);
                if (taskId == 0 || babysitterId == 0)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Missing taskId or babysitterId");
                if (!Request.Content.IsMimeMultipartContent())
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Expected multipart/form-data");

                // pehle sab jaanch (file parhne se pehle)
                JobHelper.CloseExpiredJobs(db);
                var task = db.JobTasks.Find(taskId);
                if (task == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Task not found");
                if (task.task_name == "Feed")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Feed has no photos. It is counted when you tap Start Feed.");

                var hire = db.Hires.Find(task.hire_id);
                if (hire == null || hire.babysitter_id != babysitterId)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "This is not your job.");
                if (hire.status != "InProgress")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Tasks can only be marked while the job is in progress");

                // file disk par (RAM par bojh nahi)
                string folder = PhotoFolder();
                var provider = new MultipartFormDataStreamProvider(folder);
                await Request.Content.ReadAsMultipartAsync(provider);

                var file = provider.FileData.FirstOrDefault();
                if (file == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "No photo received");

                string temp = file.LocalFileName;

                // size
                if (new FileInfo(temp).Length > 6 * 1024 * 1024)
                    return Reject(temp, "The photo is too big (6 MB at most).");

                // asal type: file ke pehle bytes se (jpg ya png), naam par bharosa nahi
                byte[] head = new byte[4];
                using (var fs = File.OpenRead(temp)) { fs.Read(head, 0, 4); }
                bool jpg = head[0] == 0xFF && head[1] == 0xD8;
                bool png = head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4E && head[3] == 0x47;
                if (!jpg && !png)
                    return Reject(temp, "Only JPG or PNG photos are allowed.");

                string newName = Guid.NewGuid().ToString("N") + (png ? ".png" : ".jpg");
                File.Move(temp, Path.Combine(folder, newName));

                db.TaskLogs.Add(new TaskLog { task_id = taskId, completed_at = DateTime.Now, photo = newName, photo_removed = false });
                db.SaveChanges();

                int count = db.TaskLogs.Count(l => l.task_id == taskId);
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Task marked done with photo", done_count = count });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        HttpResponseMessage Reject(string tempFile, string msg)
        {
            try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
            return Request.CreateResponse(HttpStatusCode.BadRequest, msg);
        }

        // Kaam: galti se Done daba diya to aakhri completion wapas (uski photo ki file bhi)
        // POST /api/Task/UndoLast?taskId=5&babysitterId=3
        [HttpPost]
        [Route("UndoLast")]
        public HttpResponseMessage UndoLast(int taskId, int babysitterId)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db);

                var task = db.JobTasks.Find(taskId);
                if (task == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Task not found");
                if (task.task_name == "Feed")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Feed count cannot be undone");

                var hire = db.Hires.Find(task.hire_id);
                if (hire == null || hire.babysitter_id != babysitterId)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "This is not your job.");
                if (hire.status != "InProgress")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Tasks can only be changed while the job is in progress");

                var last = db.TaskLogs.Where(l => l.task_id == taskId)
                    .OrderByDescending(l => l.completed_at).ThenByDescending(l => l.log_id).FirstOrDefault();
                if (last == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Nothing to undo");

                DeletePhotoFile(last.photo);
                db.TaskLogs.Remove(last);
                db.SaveChanges();

                int count = db.TaskLogs.Count(l => l.task_id == taskId);
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Undone", done_count = count });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: parent photo dekh kar delete kare. Completion (ginti) rehti hai, sirf photo jati hai
        // POST /api/Task/DeletePhoto?logId=9&parentId=16
        [HttpPost]
        [Route("DeletePhoto")]
        public HttpResponseMessage DeletePhoto(int logId, int parentId)
        {
            try
            {
                var log = db.TaskLogs.Find(logId);
                if (log == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Photo not found");

                var task = db.JobTasks.Find(log.task_id);
                var hire = task == null ? null : db.Hires.Find(task.hire_id);
                if (hire == null || !ParentOwns(hire, parentId))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");
                if (string.IsNullOrEmpty(log.photo))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "There is no photo to delete.");

                DeletePhotoFile(log.photo);
                log.photo = null;
                log.photo_removed = true;
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Photo deleted" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: parent job ke dauran (ya shuru hone se pehle) naya task add kare; babysitter ko notice
        // POST /api/Task/AddTask   { hire_id, parent_id, name }
        [HttpPost]
        [Route("AddTask")]
        public HttpResponseMessage AddTask(AddTaskModel m)
        {
            try
            {
                if (m == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is missing");

                string name = (m.name ?? "").Trim();
                if (name.Length < 2)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Please write the task (at least 2 letters).");
                if (name.Length > 100) name = name.Substring(0, 100);
                if (name.Equals("Feed", StringComparison.OrdinalIgnoreCase))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Feed is already part of every job.");

                JobHelper.CloseExpiredJobs(db);
                var hire = db.Hires.Find(m.hire_id);
                if (hire == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");
                if (!ParentOwns(hire, m.parent_id))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");
                if (hire.status != "Accepted" && hire.status != "InProgress")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "New tasks can be added only to a booking that is accepted or running.");

                var existing = db.JobTasks.Where(t => t.hire_id == m.hire_id).Select(t => t.task_name).ToList();
                if (existing.Count >= MaxTasks)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "A job can have at most " + MaxTasks + " tasks.");
                if (existing.Any(n => n.Equals(name, StringComparison.OrdinalIgnoreCase)))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This task is already in the list.");

                db.JobTasks.Add(new JobTask
                {
                    hire_id = m.hire_id,
                    task_name = name,
                    created_at = DateTime.Now,
                    added_later = hire.status == "InProgress"      // job shuru hone ke baad add hua
                });

                // babysitter ko khabar
                int pid = m.parent_id;
                string parentName = db.Parents.Where(p => p.parent_id == pid).Select(p => p.full_name).FirstOrDefault() ?? "The parent";
                if (hire.babysitter_id.HasValue)
                    JobHelper.AddNotice(db, "Babysitter", hire.babysitter_id.Value, "New task added",
                        parentName + " added a new task: " + name + ". Find it under Tasks.", hire.hire_id);

                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Task added" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: parent apna galat add kiya hua task hata sake, magar sirf jis ki koi completion nahi
        // POST /api/Task/RemoveTask?taskId=5&parentId=16
        [HttpPost]
        [Route("RemoveTask")]
        public HttpResponseMessage RemoveTask(int taskId, int parentId)
        {
            try
            {
                var task = db.JobTasks.Find(taskId);
                if (task == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Task not found");
                if (task.task_name == "Feed")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Feed cannot be removed.");

                var hire = db.Hires.Find(task.hire_id);
                if (hire == null || !ParentOwns(hire, parentId))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");
                if (hire.status != "Accepted" && hire.status != "InProgress")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Tasks can be removed only while the booking is accepted or running.");
                if (db.TaskLogs.Any(l => l.task_id == taskId))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This task has already been done, so it cannot be removed.");

                db.JobTasks.Remove(task);
                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Task removed" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }
    }
}