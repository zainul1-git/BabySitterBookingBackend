using Final_year_1_project_Api.Models;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Cors;
using System.Collections.Generic;

namespace Final_year_1_project_Api.Controllers
{
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Cry")]
    public class CryController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        // Baby phone: bachay ke rone ki tasdeeq hui
        // POST /api/Cry/Detected?childId=8
        [HttpPost]
        [Route("Detected")]
        public HttpResponseMessage Detected(int childId, bool test = false)
        {
            try
            {
                if (!db.Children.Any(c => c.child_id == childId))
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Child not found");

                // ek waqt mein ek hi event, aur band hone ke baad bhi 3 minute tak naya nahi
                //var recent = DateTime.Now.AddMinutes(-3);
                //bool busy = db.CryEvents.Any(e => e.child_id == childId &&
                //                                   (e.status != "Closed" || e.detected_at > recent));


                var recent = DateTime.Now.AddMinutes(-3);
                //bool busy = db.CryEvents.Any(e => e.child_id == childId && e.detected_at > recent);


                //bool busy = db.CryEvents.Any(e => e.child_id == childId &&
                //                   (e.status == "Alerting" || e.detected_at > recent));

                bool busy = db.CryEvents.Any(e => e.child_id == childId &&
    (e.status == "Alerting" || (e.status != "Closed" && e.detected_at > recent))); //calming video k lie


                if (busy)
                    return Request.CreateResponse(HttpStatusCode.OK, new { created = false });

                var ev = new CryEvent
                {
                    child_id = childId,
                    detected_at = DateTime.Now,
                    status = "Alerting",
                    step = 0,
                    step_started_at = DateTime.Now,
                    is_test = test,
                };
                db.CryEvents.Add(ev);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { created = true, event_id = ev.event_id });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // Is bachay ka aakhri event (test aur baad ke screens ke liye)
        // GET /api/Cry/Latest?childId=8
        //[HttpGet]
        //[Route("Latest")]
        //public HttpResponseMessage Latest(int childId)
        //{
        //    try
        //    {
        //        var ev = db.CryEvents
        //            .Where(e => e.child_id == childId)
        //            .OrderByDescending(e => e.detected_at)
        //            .Select(e => new { e.event_id, e.status, e.step, e.detected_at, e.accepted_by })
        //            .FirstOrDefault();

        //        return Request.CreateResponse(HttpStatusCode.OK, ev);
        //    }
        //    catch (Exception ex)
        //    {
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
        //    }
        //}

        // GET /api/Cry/Latest? childId = 8
[HttpGet]
[Route("Latest")]
public HttpResponseMessage Latest(int childId)
        {
            try
            {
                var ev = db.CryEvents
                    .Where(e => e.child_id == childId)
                    .OrderByDescending(e => e.detected_at)
                    .FirstOrDefault();

                if (ev == null)
                    return Request.CreateResponse(HttpStatusCode.OK, (object)null);

                CryHelper.Advance(db, ev);

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    ev.event_id,
                    ev.status,
                    ev.step,
                    ev.detected_at,
                    ev.accepted_by,
                    recipient = CryHelper.CurrentRecipient(db, ev),

                    age_seconds = (int)(DateTime.Now - ev.detected_at).TotalSeconds // calming video k lie
                });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }


        //parent ka "baby phone par chalao" ka test button isi se kaam karta hai

        // POST /api/Cry/Calm?childId=8&parentId=16
        [HttpPost]
        [Route("Calm")]
        public HttpResponseMessage Calm(int childId, int parentId)
        {
            try
            {
                if (!CryHelper.CanManageChild(db, parentId, childId))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

                var ev = new CryEvent
                {
                    child_id = childId,
                    detected_at = DateTime.Now,
                    status = "Calming",
                    is_test = true,

                    // step = CryHelper.BuildChain(db, childId).Count,

                    step = CryHelper.BuildAlertChain(db, childId).Count, //DND status k lie PARENT agar khud ko busy karna chahe

                    step_started_at = DateTime.Now
                };
                db.CryEvents.Add(ev);
                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { event_id = ev.event_id });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }




        // Event band karna
        // POST /api/Cry/Close?eventId=3
        [HttpPost]
        [Route("Close")]
        public HttpResponseMessage Close(int eventId)
        {
            try
            {
                var ev = db.CryEvents.Find(eventId);
                if (ev == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Event not found");

                if (ev.status != "Closed")
                {
                    ev.status = "Closed";
                    ev.closed_at = DateTime.Now;
                    db.SaveChanges();
                }
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Closed" });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }




        // Parent ke liye: us ke bachay ro rahe hon (pichle 2 minute, abhi tak jawab nahi)
        // GET /api/Cry/PendingForParent?parentId=16
        //[HttpGet]
        //[Route("PendingForParent")]
        //public HttpResponseMessage PendingForParent(int parentId)
        //{
        //    try
        //    {
        //        //var cutoff = DateTime.Now.AddMinutes(-2);

        //        var cutoff = DateTime.Now.AddSeconds(-35);
        //        var list = db.CryEvents
        //            .Where(e => e.status == "Alerting" && e.detected_at > cutoff &&
        //                        db.Children.Any(c => c.child_id == e.child_id && c.parent_id == parentId))
        //            .OrderByDescending(e => e.detected_at)
        //            .Select(e => new
        //            {
        //                e.event_id,
        //                e.child_id,
        //                e.detected_at,
        //                child_name = db.Children.Where(c => c.child_id == e.child_id).Select(c => c.name).FirstOrDefault()
        //            })
        //            .ToList();
        //        return Request.CreateResponse(HttpStatusCode.OK, list);
        //    }
        //    catch (Exception ex)
        //    {
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
        //    }
        //}





        // GET /api/Cry/PendingForParent?parentId=16   (sirf jis ki baari hai)
        [HttpGet]
        [Route("PendingForParent")]
        public HttpResponseMessage PendingForParent(int parentId)
        {
            try
            {
                var cutoff = DateTime.Now.AddMinutes(-15);
                var candidates = db.CryEvents.Where(e => e.status == "Alerting" && e.detected_at > cutoff).ToList();

                var result = new System.Collections.Generic.List<object>();
                foreach (var ev in candidates)
                {
                    CryHelper.Advance(db, ev);
                    if (CryHelper.CurrentRecipient(db, ev) == "P:" + parentId)
                    {
                        string childName = db.Children.Where(c => c.child_id == ev.child_id).Select(c => c.name).FirstOrDefault();
                        int left = Math.Max(0, CryHelper.StepSeconds - (int)(DateTime.Now - ev.step_started_at).TotalSeconds);
                        result.Add(new { ev.event_id, ev.child_id, ev.detected_at, child_name = childName, seconds_left = left });
                    }
                }
                return Request.CreateResponse(HttpStatusCode.OK, result);
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }





        // Parent ne call accept ki
        // POST /api/Cry/Accept?eventId=3&parentId=16
        //[HttpPost]
        //[Route("Accept")]
        //public HttpResponseMessage Accept(int eventId, int parentId)
        //{
        //    try
        //    {
        //        var ev = db.CryEvents.Find(eventId);
        //        if (ev == null)
        //            return Request.CreateResponse(HttpStatusCode.NotFound, "Event not found");

        //        if (!db.Children.Any(c => c.child_id == ev.child_id && c.parent_id == parentId))
        //            return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

        //        //if (ev.status != "Alerting")
        //        //    return Request.CreateResponse(HttpStatusCode.OK, new { accepted = false });


        //        if (ev.status != "Alerting" || ev.detected_at < DateTime.Now.AddSeconds(-35))
        //            return Request.CreateResponse(HttpStatusCode.OK, new { accepted = false });


        //        ev.status = "Accepted";
        //        ev.accepted_by = db.Parents.Where(p => p.parent_id == parentId).Select(p => p.full_name).FirstOrDefault();
        //        db.SaveChanges();

        //        return Request.CreateResponse(HttpStatusCode.OK, new { accepted = true, child_id = ev.child_id });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
        //    }
        //}


        // POST /api/Cry/Accept?eventId=3&parentId=16

        [HttpPost]
        [Route("Accept")]
        public HttpResponseMessage Accept(int eventId, int parentId)
        {
            try
            {
                var ev = db.CryEvents.Find(eventId);
                if (ev == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Event not found");

                CryHelper.Advance(db, ev);
                if (CryHelper.CurrentRecipient(db, ev) != "P:" + parentId)
                    return Request.CreateResponse(HttpStatusCode.OK, new { accepted = false });

                ev.status = "Accepted";
                ev.accepted_by = db.Parents.Where(p => p.parent_id == parentId).Select(p => p.full_name).FirstOrDefault();
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { accepted = true, child_id = ev.child_id });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }



        // Decline: alert foran agle bande ko
        // POST /api/Cry/Decline?eventId=3&parentId=16

        [HttpPost]
        [Route("Decline")]
        public HttpResponseMessage Decline(int eventId, int parentId)
        {
            try
            {
                var ev = db.CryEvents.Find(eventId);
                if (ev == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Event not found");

                CryHelper.Advance(db, ev);
                if (CryHelper.CurrentRecipient(db, ev) != "P:" + parentId)
                    return Request.CreateResponse(HttpStatusCode.OK, new { declined = false });

                //int total = CryHelper.BuildChain(db, ev.child_id).Count;

                int total = CryHelper.BuildAlertChain(db, ev.child_id).Count; // Parent k DND status k lie

                ev.step += 1;
                ev.step_started_at = DateTime.Now;
                if (ev.step >= total) { ev.status = "Calming"; ev.step = total; }
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { declined = true });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }





        static string Outcome(CryEvent e)
        {
            if (!string.IsNullOrEmpty(e.accepted_by)) return "Answered by " + e.accepted_by;
            if (e.status == "Alerting") return "Alert in progress";
            return "Nobody answered";
        }

        // Ek job ke dauran rone ki ginti aur fehrist
        // GET /api/Cry/ForJob?hireId=5&parentId=16
        [HttpGet]
        [Route("ForJob")]
        public HttpResponseMessage ForJob(int hireId, int parentId)
        {
            try
            {
                var hire = db.Hires.Find(hireId);
                if (hire == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Job not found");

                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                if (hire.parent_id == null || !owners.Contains(hire.parent_id.Value))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

                if (hire.started_at == null)
                    return Request.CreateResponse(HttpStatusCode.OK, new { count = 0, events = new List<object>() });

                DateTime from = hire.started_at.Value;
                DateTime to = hire.completed_at ?? DateTime.Now;
                var kids = JobHelper.ChildIdsOf(db, hire.hire_id, hire.child_id);

                var events = db.CryEvents
                    .Where(e => kids.Contains(e.child_id) && !e.is_test && e.detected_at >= from && e.detected_at <= to)
                    .OrderBy(e => e.detected_at).ToList();
                var names = db.Children.Where(c => kids.Contains(c.child_id)).ToDictionary(c => c.child_id, c => c.name);

                var list = events.Select(e => new
                {
                    e.event_id,
                    e.detected_at,
                    child_name = names.ContainsKey(e.child_id) ? names[e.child_id] : "",
                    outcome = Outcome(e)
                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, new { count = list.Count, events = list });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // Ek bachay ki saari purani alerts, aur us waqt kaun si babysitter job par thi
        // GET /api/Cry/History?parentId=16&childId=8
        [HttpGet]
        [Route("History")]
        public HttpResponseMessage History(int parentId, int childId)
        {
            try
            {
                if (!CryHelper.CanManageChild(db, parentId, childId))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

                string childName = db.Children.Where(c => c.child_id == childId).Select(c => c.name).FirstOrDefault();
                var events = db.CryEvents.Where(e => e.child_id == childId && !e.is_test)
                               .OrderByDescending(e => e.detected_at).Take(100).ToList();

                //var jobs = db.Hires
                //    .Where(h => h.started_at != null &&
                //                (h.child_id == childId || db.HireChilds.Any(x => x.hire_id == h.hire_id && x.child_id == childId)))
                //    .Select(h => new { h.babysitter_id, h.started_at, h.completed_at }).ToList();


                // Step 1: is bachay ki jobs ki ids (junction table se, seedhi query)
                var hireIdsOfChild = db.HireChilds.Where(x => x.child_id == childId).Select(x => x.hire_id).ToList();

                // Step 2: un jobs ki tafseel (List<int>.Contains EF mein theek chalta hai)
                var jobs = db.Hires
                    .Where(h => h.started_at != null && (h.child_id == childId || hireIdsOfChild.Contains(h.hire_id)))
                    .Select(h => new { h.babysitter_id, h.started_at, h.completed_at }).ToList();


                var sitterIds = jobs.Select(j => (int)j.babysitter_id).Distinct().ToList();
                var sitterNames = db.Babysitters.Where(b => sitterIds.Contains(b.babysitter_id))
                                    .ToDictionary(b => b.babysitter_id, b => b.full_name);

                var list = events.Select(e =>
                {
                    var job = jobs.FirstOrDefault(j => j.started_at <= e.detected_at &&
                                                       e.detected_at <= (j.completed_at ?? DateTime.Now));
                    string sitter = null;
                    if (job != null)
                    {
                        int sid = (int)job.babysitter_id;
                        sitter = sitterNames.ContainsKey(sid) ? sitterNames[sid] : null;
                    }
                    return new { e.event_id, e.detected_at, child_name = childName, outcome = Outcome(e), babysitter_name = sitter };
                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, new { child_name = childName, total = list.Count, events = list });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }




    }
}