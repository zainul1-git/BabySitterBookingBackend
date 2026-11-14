using Final_year_1_project_Api.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Cors;
using System.Web.Http.Results;

namespace Final_year_1_project_Api.Controllers
{
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Hire")]
    public class HireController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        //[HttpPost]
        //[Route("CreateRequest")]
        //public HttpResponseMessage CreateRequest(HireRequestModel model)
        //{
        //    try
        //    {
        //        if (model == null)
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");

        //        var hire = new Hire
        //        {
        //            parent_id = model.parent_id,
        //            babysitter_id = model.babysitter_id,
        //            child_id = model.child_id,
        //            date = model.date,
        //            start_time = TimeSpan.Parse(model.start_time),
        //            end_time = TimeSpan.Parse(model.end_time),
        //            status = "Pending",
        //            requested_at = DateTime.Now
        //        };

        //        db.Hires.Add(hire);
        //        db.SaveChanges();

        //        return Request.CreateResponse(HttpStatusCode.OK, new { message = "Hire request sent", hire_id = hire.hire_id });
        //    }
        //    catch (Exception ex)
        //    {
        //        var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
        //    }
        //}



        [HttpPost]
        [Route("CreateRequest")]
        public HttpResponseMessage CreateRequest(HireRequestModel model)
        {
            try
            {
                if (model == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");

                var hire = new Hire
                {
                    parent_id = model.parent_id,
                    babysitter_id = model.babysitter_id,
                    child_id = model.child_id,
                    date = model.date,
                    start_time = TimeSpan.Parse(model.start_time),
                    end_time = TimeSpan.Parse(model.end_time),
                    status = "Pending",
                    requested_at = DateTime.Now
                };

                db.Hires.Add(hire);
                db.SaveChanges();

                // 🔥 NEW: tasks save karo. Feed hamesha shamil hota hai, chahe app bheje ya na bheje
                var taskNames = (model.tasks ?? new List<string>())
                    .Select(t => (t ?? "").Trim())
                    .Where(t => t.Length > 0 && !t.Equals("Feed", StringComparison.OrdinalIgnoreCase))
                    .Select(t => t.Length > 100 ? t.Substring(0, 100) : t)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                taskNames.Insert(0, "Feed");

                foreach (var name in taskNames)
                    db.JobTasks.Add(new JobTask { hire_id = hire.hire_id, task_name = name, created_at = DateTime.Now });
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Hire request sent", hire_id = hire.hire_id });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        [HttpGet]
        [Route("RequestsForBabysitter")]
        public HttpResponseMessage RequestsForBabysitter(int babysitterId)
        {
            try
            {
                var requests = db.Hires
                    .Where(h => h.babysitter_id == babysitterId && h.status == "Pending")
                    .OrderByDescending(h => h.requested_at)
                    .Select(h => new
                    {
                        h.hire_id,
                        h.date,
                        h.start_time,
                        h.end_time,
                        h.status,
                        h.requested_at,
                        parent_name = db.Parents.Where(p => p.parent_id == h.parent_id).Select(p => p.full_name).FirstOrDefault(),
                        parent_phone = db.Parents.Where(p => p.parent_id == h.parent_id).Select(p => p.phone_no).FirstOrDefault(),
                        child_id = h.child_id,
                        child_name = db.Children.Where(c => c.child_id == h.child_id).Select(c => c.name).FirstOrDefault(),
                        child_age = db.Children.Where(c => c.child_id == h.child_id).Select(c => c.age).FirstOrDefault()
                    })
                    .ToList();

                //return Request.CreateResponse(HttpStatusCode.OK, requests);
                var hireIds = requests.Select(r => r.hire_id).ToList();
                var taskRows = db.JobTasks
                    .Where(t => hireIds.Contains(t.hire_id))
                    .Select(t => new { t.hire_id, t.task_name })
                    .ToList();

                var result = requests.Select(r => new
                {
                    r.hire_id,
                    r.date,
                    r.start_time,
                    r.end_time,
                    r.status,
                    r.requested_at,
                    r.parent_name,
                    r.parent_phone,
                    r.child_id,
                    r.child_name,
                    r.child_age,
                    tasks = taskRows.Where(t => t.hire_id == r.hire_id).Select(t => t.task_name).ToList()
                }).ToList();


                return Request.CreateResponse(HttpStatusCode.OK, result);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        [HttpPost]
        [Route("RespondToRequest")]
        public HttpResponseMessage RespondToRequest(RespondToRequestModel model)
        {
            try
            {
                if (model == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");

                if (model.status != "Accepted" && model.status != "Rejected")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Status must be Accepted or Rejected");

                var hire = db.Hires.Find(model.hire_id);
                if (hire == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Hire request not found");

                hire.status = model.status;
                hire.responded_at = DateTime.Now;
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Request " + model.status });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        [HttpPost]
        [Route("StartJob")]
        public HttpResponseMessage StartJob(int hireId)
        {
            try
            {
                var hire = db.Hires.Find(hireId);
                if (hire == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Hire request not found");

                if (hire.status != "Accepted")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Job is not in Accepted state");

                hire.status = "InProgress";
                hire.started_at = DateTime.Now;
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Job started", started_at = hire.started_at });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        [HttpPost]
        [Route("EndJob")]
        public HttpResponseMessage EndJob(int hireId)
        {
            try
            {
                var hire = db.Hires.Find(hireId);
                if (hire == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Hire request not found");

                if (hire.status != "InProgress")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Job is not in progress");

                hire.status = "Completed";
                hire.completed_at = DateTime.Now;
                db.SaveChanges();

                var durationMinutes = hire.started_at != null
                    ? (int)(hire.completed_at.Value - hire.started_at.Value).TotalMinutes
                    : 0;

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    message = "Job completed",
                    completed_at = hire.completed_at,
                    duration_minutes = durationMinutes
                });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        [HttpGet]
        [Route("GetJob")]
        public HttpResponseMessage GetJob(int hireId)
        {
            try
               
            {
                JobHelper.CloseExpiredJobs(db);// jitny duration ki job ho utny time baad khud hi job khatam ho jaye

                var hire = db.Hires
                    .Where(h => h.hire_id == hireId)
                    //        .Select(h => new
                    //        {
                    //            h.hire_id,
                    //            h.status,
                    //            h.date,
                    //            h.start_time,
                    //            h.end_time,
                    //            h.started_at,
                    //            h.completed_at,
                    //            h.parent_id,
                    //            h.babysitter_id,
                    //            h.child_id,
                    //            parent_name = db.Parents.Where(p => p.parent_id == h.parent_id).Select(p => p.full_name).FirstOrDefault(),
                    //            babysitter_name = db.Babysitters.Where(b => b.babysitter_id == h.babysitter_id).Select(b => b.full_name).FirstOrDefault(),
                    //            babysitter_charges = db.Babysitters.Where(b => b.babysitter_id == h.babysitter_id).Select(b => b.charges).FirstOrDefault(),
                    //            child_name = db.Children.Where(c => c.child_id == h.child_id).Select(c => c.name).FirstOrDefault(),
                    //            child_age = db.Children.Where(c => c.child_id == h.child_id).Select(c => c.age).FirstOrDefault()
                    //        })
                    //        .FirstOrDefault();

                    //    if (hire == null)
                    //        return Request.CreateResponse(HttpStatusCode.NotFound, "Hire request not found");

                    //    return Request.CreateResponse(HttpStatusCode.OK, hire);
                    //}



                    .Select(h => new
                    {
                        h.hire_id,
                        h.status,
                        h.date,
                        h.start_time,
                        h.end_time,
                        h.started_at,
                        h.completed_at,
                        h.parent_id,
                        h.babysitter_id,
                        h.child_id,
                        parent_name = db.Parents.Where(p => p.parent_id == h.parent_id).Select(p => p.full_name).FirstOrDefault(),
                        babysitter_name = db.Babysitters.Where(b => b.babysitter_id == h.babysitter_id).Select(b => b.full_name).FirstOrDefault(),
                        babysitter_charges = db.Babysitters.Where(b => b.babysitter_id == h.babysitter_id).Select(b => b.charges).FirstOrDefault(),
                        child_name = db.Children.Where(c => c.child_id == h.child_id).Select(c => c.name).FirstOrDefault(),
                        child_age = db.Children.Where(c => c.child_id == h.child_id).Select(c => c.age).FirstOrDefault()
                    })
.FirstOrDefault();

                if (hire == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Hire request not found");

                // 🔥 NEW: duration calculate karo agar job complete ho chuki hai
                int? durationMinutes = null;
                if (hire.started_at != null && hire.completed_at != null)
                {
                    durationMinutes = (int)(hire.completed_at.Value - hire.started_at.Value).TotalMinutes;
                }

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    hire.hire_id,
                    hire.status,
                    hire.date,
                    hire.start_time,
                    hire.end_time,
                    hire.started_at,
                    hire.completed_at,
                    hire.parent_id,
                    hire.babysitter_id,
                    hire.child_id,
                    hire.parent_name,
                    hire.babysitter_name,
                    hire.babysitter_charges,
                    hire.child_name,
                    hire.child_age,
                    duration_minutes = durationMinutes
                });
            }

            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        [HttpGet]
        [Route("JobsForParent")]
        public HttpResponseMessage JobsForParent(int parentId)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db); //jitny duration ki job ho utny time baad khud hi job khatam ho jaye

                var jobs = db.Hires
                    .Where(h => h.parent_id == parentId)
                    .OrderByDescending(h => h.requested_at)
                    .Select(h => new
                    {
                        h.hire_id,
                        h.date,
                        h.start_time,
                        h.end_time,
                        h.status,
                        h.started_at,
                        h.completed_at,
                        babysitter_id = h.babysitter_id,
                        babysitter_name = db.Babysitters.Where(b => b.babysitter_id == h.babysitter_id).Select(b => b.full_name).FirstOrDefault(),
                        child_name = db.Children.Where(c => c.child_id == h.child_id).Select(c => c.name).FirstOrDefault()
                    })
                    .ToList();

                return Request.CreateResponse(HttpStatusCode.OK, jobs);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        [HttpGet]
        [Route("JobsForBabysitter")]
        public HttpResponseMessage JobsForBabysitter(int babysitterId)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db); // jitny duration ki job ho utny time baad khud hi job khatam ho jaye

                //var jobs = db.Hires
                //    .Where(h => h.babysitter_id == babysitterId && h.status != "Pending" && h.status != "Rejected")
                //    .OrderByDescending(h => h.requested_at)
                //    .Select(h => new
                //    {
                //        h.hire_id,
                //        h.date,
                //        h.start_time,
                //        h.end_time,
                //        h.status,
                //        h.started_at,
                //        h.completed_at,
                //        parent_name = db.Parents.Where(p => p.parent_id == h.parent_id).Select(p => p.full_name).FirstOrDefault(),
                //        child_name = db.Children.Where(c => c.child_id == h.child_id).Select(c => c.name).FirstOrDefault()
                //    })
                //    .ToList();

                //return Request.CreateResponse(HttpStatusCode.OK, jobs);

                var jobs = db.Hires
    .Where(h => h.babysitter_id == babysitterId && h.status != "Pending" && h.status != "Rejected")
    .OrderByDescending(h => h.requested_at)
    .Select(h => new
    {
        h.hire_id,
        h.date,
        h.start_time,
        h.end_time,
        h.status,
        h.started_at,
        h.completed_at,
        h.parent_id,
        parent_name = db.Parents.Where(p => p.parent_id == h.parent_id).Select(p => p.full_name).FirstOrDefault(),
        child_name = db.Children.Where(c => c.child_id == h.child_id).Select(c => c.name).FirstOrDefault(),
        // 🔥 NEW: kya is job ko babysitter already rate kar chuki hai?
        has_rated_parent = db.ParentRatings.Any(r => r.hire_id == h.hire_id) // completed jobs mein parent ko rate karny k lie
    })
    .ToList();

                return Request.CreateResponse(HttpStatusCode.OK, jobs);
            }


            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        [HttpPost]
        [Route("SubmitRating")]
        public HttpResponseMessage SubmitRating(SubmitRatingModel model)
        {
            try
            {
                if (model == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");

                if (model.rating < 1 || model.rating > 5)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Rating must be between 1 and 5");

                var rating = new Rating
                {
                    hire_id = model.hire_id,
                    parent_id = model.parent_id,
                    babysitter_id = model.babysitter_id,
                    child_id = model.child_id,
                    rating1 = model.rating, // ⚠️ agar error aaye "rating1 does not exist", to Rating.cs khol ke dekhein property ka asal naam kya hai (rating ya Rating) aur wahi likhein
                    comment = model.comment,
                    rated_at = DateTime.Now
                };

                db.Ratings.Add(rating);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Rating submitted" });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }


        // 🔥 Babysitter parent ko rate karti hai (job khatam hone ke baad)
        // POST /api/Hire/SubmitParentRating
        // { "hire_id":5, "parent_id":1, "babysitter_id":2, "rating":5, "comment":"Great parent!" }
        [HttpPost]
        [Route("SubmitParentRating")]
        public HttpResponseMessage SubmitParentRating(SubmitParentRatingModel model)
        {
            try
            {
                if (model == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");

                if (model.rating < 1 || model.rating > 5)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Rating must be between 1 and 5");

                var rating = new ParentRating
                {
                    hire_id = model.hire_id,
                    parent_id = model.parent_id,
                    babysitter_id = model.babysitter_id,
                    rating = model.rating,   // ⚠️ agar EF ne "rating1" naam diya ho (class-clash ki wajah se), to yahan "rating1" likhein
                    comment = model.comment,
                    rated_at = DateTime.Now
                };

                db.ParentRatings.Add(rating);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Parent rating submitted" });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }
    }
}