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
    [RoutePrefix("api/Task")]
    public class TaskController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        // Job ke saare tasks, count aur aakhri dafa ka time (babysitter aur parent dono use karte hain)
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

                var kids = (from x in db.HireChilds
                            join c in db.Children on x.child_id equals c.child_id
                            where x.hire_id == hireId
                            select new { c.child_id, c.name }).ToList();

                var tasks = db.JobTasks
                    .Where(t => t.hire_id == hireId)
                    .Select(t => new
                    {
                        t.task_id,
                        t.task_name,
                        done_count = db.TaskLogs.Count(l => l.task_id == t.task_id),
                        last_done_at = db.TaskLogs.Where(l => l.task_id == t.task_id)
                                                  .Max(l => (DateTime?)l.completed_at)
                    })
                    .ToList()
                    .OrderBy(t => t.task_name == "Feed" ? 0 : 1)
                    .ThenBy(t => t.task_id)
                    .ToList();

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    hire_id = hireId,
                    status = hire.status,
                    child_id = hire.child_id,
                    tasks = tasks,
                    children = kids,
                });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        // Babysitter ne task ek dafa kiya: ek completion add
        // POST /api/Task/MarkDone?taskId=5
        [HttpPost]
        [Route("MarkDone")]
        public HttpResponseMessage MarkDone(int taskId)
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
                if (hire == null || hire.status != "InProgress")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Tasks can only be marked while the job is in progress");

                db.TaskLogs.Add(new TaskLog { task_id = taskId, completed_at = DateTime.Now });
                db.SaveChanges();

                int count = db.TaskLogs.Count(l => l.task_id == taskId);
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Task marked done", done_count = count });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        // Galti se Done daba diya to aakhri completion wapas
        // POST /api/Task/UndoLast?taskId=5
        [HttpPost]
        [Route("UndoLast")]
        public HttpResponseMessage UndoLast(int taskId)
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
                if (hire == null || hire.status != "InProgress")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Tasks can only be changed while the job is in progress");

                var last = db.TaskLogs
                    .Where(l => l.task_id == taskId)
                    .OrderByDescending(l => l.completed_at)
                    .ThenByDescending(l => l.log_id)
                    .FirstOrDefault();

                if (last == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Nothing to undo");

                db.TaskLogs.Remove(last);
                db.SaveChanges();

                int count = db.TaskLogs.Count(l => l.task_id == taskId);
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Undone", done_count = count });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }
    }
}