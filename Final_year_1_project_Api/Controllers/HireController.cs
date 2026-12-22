using Final_year_1_project_Api.Models;
using Microsoft.Ajax.Utilities;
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



                // Job bachay ke maalik ke naam banti hai, chahe booking linked parent ne ki ho

                //Link parnter sarry wo kaam kar saky jo main acc parent karta hai, hire , alerts dekh saky, FeedClips dekh saky
                int ownerId = model.parent_id;
                if (model.child_id.HasValue)
                {
                    int? childOwner = db.Children.Where(c => c.child_id == model.child_id.Value)
                                                 .Select(c => c.parent_id).FirstOrDefault();
                    if (childOwner.HasValue && childOwner.Value != model.parent_id)
                    {
                        //if (!CryHelper.CanAccessChild(db, model.parent_id, model.child_id.Value)) 

                        if (!CryHelper.CanManageChild(db, model.parent_id, model.child_id.Value))

                            //Do jagah CanAccessChild ko CanManageChild karna zaroori hai

                            //  Warna rishtedar bhi hire kar lega:
                            return Request.CreateResponse(HttpStatusCode.Forbidden, "You cannot hire for this child.");
                        ownerId = childOwner.Value;
                    }
                }


                // block ki hui babysitter ko hire nahi kar sakte (Hire again se bhi nahi)
                if (db.BlockedBabysitters.Any(x => x.parent_id == model.parent_id && x.babysitter_id == model.babysitter_id))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "You have blocked this babysitter. Unblock her to hire.");



                // takrao: babysitter ya bachay ki us waqt pehle se accepted ya chalti job agar job already chalrahi ho tou request na jaye
                TimeSpan reqStart = TimeSpan.Parse(model.start_time);
                TimeSpan reqEnd = TimeSpan.Parse(model.end_time);





                // bachay ki umar aur gender babysitter ki pasand ke mutabiq?
                if (model.child_id.HasValue)
                {
                    string fit = JobHelper.ChildFitProblem(db, model.babysitter_id, model.child_id.Value);
                    if (fit != null)
                        return Request.CreateResponse(HttpStatusCode.BadRequest, fit);
                }



                string clash = JobHelper.FindConflict(db, model.babysitter_id, model.child_id, model.date, reqStart, reqEnd);
                if (clash == "sitter")
                    return Request.CreateResponse(HttpStatusCode.BadRequest,
                        "This babysitter is already booked at that time. Please choose another time or another babysitter.");
                if (clash == "child")
                    return Request.CreateResponse(HttpStatusCode.BadRequest,
                        "This child already has a babysitter booked at that time.");


                // jagah: pin ya pata, kam az kam ek zaroori
                string address = (model.job_address ?? "").Trim();
                if (address.Length > 200) address = address.Substring(0, 200);
                bool hasPin = model.job_lat.HasValue && model.job_lng.HasValue;

                if (!hasPin && address.Length < 5)
                    return Request.CreateResponse(HttpStatusCode.BadRequest,
                        "Please tell us where the babysitter should come: pin the location on the map or type the address.");

                // pin babysitter ke radius ke andar hona chahiye
                if (hasPin)
                {
                    var sitterLoc = db.Babysitters
                        .Where(b => b.babysitter_id == model.babysitter_id)
                        .Select(b => new { b.latitude, b.longitude, b.radius_km })
                        .FirstOrDefault();

                    if (sitterLoc != null && sitterLoc.latitude.HasValue && sitterLoc.longitude.HasValue && sitterLoc.radius_km.HasValue)
                    {
                        double km = JobHelper.DistanceKm(
                            model.job_lat.Value, model.job_lng.Value,
                            Convert.ToDouble(sitterLoc.latitude.Value), Convert.ToDouble(sitterLoc.longitude.Value));
                        double radius = Convert.ToDouble(sitterLoc.radius_km.Value);

                        if (km > radius)
                            return Request.CreateResponse(HttpStatusCode.BadRequest,
                                "This location is " + km.ToString("F1") + " km from the babysitter, but she works only within " +
                                radius.ToString("F0") + " km.");
                    }
                }




                // babysitter ki ghante ki qeemat job ke waqt save (baad mein qeemat badle to purani jobs ki rakam na badle)
                //IN APP TIME EXTENSION K LIE
                decimal sitterRate = Convert.ToDecimal(
                    db.Babysitters.Where(b => b.babysitter_id == model.babysitter_id).Select(b => b.charges).FirstOrDefault());


                var hire = new Hire
                {
                    //parent_id = model.parent_id,
                    parent_id = ownerId, //Link partner ko saari wo access deny k lie jo main parent  k paas ha
                    babysitter_id = model.babysitter_id,
                    child_id = model.child_id,
                    date = model.date,
                    start_time = TimeSpan.Parse(model.start_time),
                    end_time = TimeSpan.Parse(model.end_time),
                    status = "Pending",
                    requested_at = DateTime.Now,
                    rate_per_hour = sitterRate,
                    payment_status = "Unpaid",

                    job_lat = model.job_lat,
                    job_lng = model.job_lng,
                    job_address = address.Length == 0 ? null : address,
                };

                db.Hires.Add(hire);
                db.SaveChanges();


                // is babysitter ki jo recommendation is parent ko aayi thi wo ab hire ho gayi, list se hata do
                var recs = db.BabysitterRecommendations
                    .Where(r => r.to_parent_id == model.parent_id && r.babysitter_id == model.babysitter_id)
                    .ToList();
                if (recs.Count > 0)
                {
                    foreach (var r in recs)
                        db.BabysitterRecommendations.Remove(r);
                    db.SaveChanges();
                }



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

                        h.job_lat,
                        h.job_lng,
                        h.job_address,

                        //babysitter ko parent ki rating show ho
                        parent_rating_avg = db.ParentRatings.Where(pr => pr.parent_id == h.parent_id).Average(pr => (double?)pr.rating),
                        parent_rating_count = db.ParentRatings.Count(pr => pr.parent_id == h.parent_id),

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


                var me = db.Babysitters.Where(b => b.babysitter_id == babysitterId)
           .Select(b => new { b.latitude, b.longitude }).FirstOrDefault();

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


                    r.job_lat,
                    r.job_lng,
                    r.job_address,

                    parent_rating = r.parent_rating_count == 0 ? (double?)null : Math.Round(r.parent_rating_avg ?? 0, 1),
                    r.parent_rating_count, //babysitter ko parent ki rating show ho


                    distance_km = (r.job_lat.HasValue && r.job_lng.HasValue && me != null && me.latitude.HasValue && me.longitude.HasValue)
    ? (double?)Math.Round(JobHelper.DistanceKm(r.job_lat.Value, r.job_lng.Value,
          Convert.ToDouble(me.latitude.Value), Convert.ToDouble(me.longitude.Value)), 1)
    : null,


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

                // agar already job chal rahi ho tou request na jaye, agar babaysitter ko 2 reqs aye hain tou agar aik accept kr le job tou 2nd ko accept na kar saky aur wo remove ho jaye , yewalaa kaam
                if (hire.status != "Pending")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This request is no longer pending.");

                if (model.status == "Accepted")
                {
                    string clash = JobHelper.FindConflict(db, (int)hire.babysitter_id, hire.child_id,
                        (DateTime)hire.date, (TimeSpan)hire.start_time, (TimeSpan)hire.end_time, hire.hire_id);
                    if (clash == "sitter")
                        return Request.CreateResponse(HttpStatusCode.BadRequest,
                            "You already have another job at this time, so you cannot accept this one.");
                    if (clash == "child")
                        return Request.CreateResponse(HttpStatusCode.BadRequest,
                            "The parent has already booked another babysitter for this child at this time. Please decline this request.");
                }

                hire.status = model.status;
                hire.responded_at = DateTime.Now;
                db.SaveChanges();


                if (model.status == "Accepted")
                    JobHelper.RejectOverlappingPending(db, hire);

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

                // agar already job chal rahi ho tou request na jaye, agar babaysitter ko 2 reqs aye hain tou agar aik accept kr le job tou 2nd ko accept na
                if (db.Hires.Any(h => h.hire_id != hire.hire_id && h.babysitter_id == hire.babysitter_id && h.status == "InProgress"))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This babysitter is already on another job right now.");

                int? startChild = hire.child_id;
                if (startChild != null && db.Hires.Any(h => h.hire_id != hire.hire_id && h.child_id == startChild && h.status == "InProgress"))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This child already has a job in progress.");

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

                JobHelper.SettleAmount(db, hire); //Payment and Earning k lie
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

                //Link parnter sarry wo kaam kar saky jo main acc parent karta hai, hire , alerts dekh saky, FeedClips dekh saky
                var ownerIds = CryHelper.FamilyOwnerIds(db, parentId);

                var jobs = db.Hires
                     //.Where(h => h.parent_id == parentId)

                     .Where(h => h.parent_id != null && ownerIds.Contains(h.parent_id.Value))//Link parnter sarry wo kaam kar saky jo main acc parent karta hai, hire , alerts dekh saky, FeedClips dekh saky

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



        // GET /api/Hire/LastLocation?parentId=16 HIRE AGAIN KARNY K LIE jo location aati parent jo behjta apni location
        [HttpGet]
        [Route("LastLocation")]
        public HttpResponseMessage LastLocation(int parentId)
        {
            try
            {
                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                var last = db.Hires
                    .Where(h => h.parent_id != null && owners.Contains(h.parent_id.Value) &&
                                (h.job_lat != null || h.job_address != null))
                    .OrderByDescending(h => h.hire_id)
                    .Select(h => new { h.job_lat, h.job_lng, h.job_address })
                    .FirstOrDefault();

                return Request.CreateResponse(HttpStatusCode.OK, last);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }



        // Profile screen ke liye: bachay aur har ek ka "is babysitter ke liye theek hai ya nahi"
        // GET /api/Hire/ChildrenForSitter?parentId=16&babysitterId=3
        [HttpGet]
        [Route("ChildrenForSitter")]
        public HttpResponseMessage ChildrenForSitter(int parentId, int babysitterId)
        {
            try
            {
                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                var kids = db.Children
                    .Where(c => c.parent_id != null && owners.Contains(c.parent_id.Value))
                    .Select(c => new { c.child_id, c.name, c.age })
                    .ToList();

                var list = kids.Select(k =>
                {
                    string problem = JobHelper.ChildFitProblem(db, babysitterId, k.child_id);
                    return new { k.child_id, k.name, k.age, ok = problem == null, reason = problem };
                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, list);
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

        h.job_lat,
        h.job_lng,
        h.job_address,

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