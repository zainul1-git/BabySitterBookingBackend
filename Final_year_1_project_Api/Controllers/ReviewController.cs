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
    public class ReviewReplyModel
    {
        public int review_id { get; set; }
        public int babysitter_id { get; set; }
        public string text { get; set; }
    }

    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Review")]
    public class ReviewController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        // Kaam: babysitter ke apne reviews, average, ginti. cleared=false -> normal list, true -> clear kiye hue
        // GET /api/Review/Mine?babysitterId=3&cleared=false
        [HttpGet]
        [Route("Mine")]
        public HttpResponseMessage Mine(int babysitterId, bool cleared = false)
        {
            try
            {
                // 1) saare reviews: average aur ginti SAB par hoti hai (clear kiye hue par bhi, taake dhoka na ho)
                var all = db.Ratings.Where(r => r.babysitter_id == babysitterId).ToList();
                int count = all.Count;
                double avg = count == 0 ? 0 : Math.Round(all.Average(r => Convert.ToDouble(r.rating1)), 1);
                int unreplied = all.Count(r => !r.is_cleared && string.IsNullOrEmpty(r.reply_text));
                int clearedCount = all.Count(r => r.is_cleared);

                // 2) jo tab dikhana hai
                var shown = all.Where(r => r.is_cleared == cleared)
                               .OrderByDescending(r => r.rated_at).Take(100).ToList();

                // 3) parent ke naam, job ki tareekh, bachon ke naam: chhoti alag queries, baqi memory mein
                var parentIds = shown.Select(r => Convert.ToInt32(r.parent_id)).Distinct().ToList();
                var parentNames = db.Parents.Where(p => parentIds.Contains(p.parent_id))
                                    .ToDictionary(p => p.parent_id, p => p.full_name);

                var hireIds = shown.Select(r => Convert.ToInt32(r.hire_id)).Where(x => x > 0).Distinct().ToList();
                var hireDates = db.Hires.Where(h => hireIds.Contains(h.hire_id))
                                  .Select(h => new { h.hire_id, h.date }).ToList()
                                  .ToDictionary(h => h.hire_id, h => h.date);
                var childNames = JobHelper.ChildNamesMap(db, hireIds);

                var reviews = shown.Select(r =>
                {
                    int pid = Convert.ToInt32(r.parent_id);
                    int hid = Convert.ToInt32(r.hire_id);
                    return new
                    {
                        review_id = r.rating_id,
                        rating = Convert.ToInt32(r.rating1),
                        r.comment,
                        r.rated_at,
                        parent_name = parentNames.ContainsKey(pid) ? parentNames[pid] : "Parent",
                        child_names = childNames.ContainsKey(hid) ? childNames[hid] : "",
                        job_date = hireDates.ContainsKey(hid) ? hireDates[hid] : (DateTime?)null,
                        r.reply_text,
                        r.replied_at,
                        is_cleared = r.is_cleared
                    };
                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    avg = avg,
                    count = count,
                    unreplied = unreplied,
                    cleared_count = clearedCount,
                    reviews = reviews
                });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: review par jawab dena (ya purana jawab badalna); parent ko khabar
        // POST /api/Review/Reply   { review_id, babysitter_id, text }
        [HttpPost]
        [Route("Reply")]
        public HttpResponseMessage Reply(ReviewReplyModel model)
        {
            try
            {
                if (model == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is missing");

                string text = (model.text ?? "").Trim();
                if (text.Length < 2)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Please write your reply.");
                if (text.Length > 300) text = text.Substring(0, 300);

                var r = db.Ratings.Find(model.review_id);
                if (r == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Review not found");

                // sirf apne review par jawab
                if (r.babysitter_id != model.babysitter_id)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "This is not your review.");

                bool edited = !string.IsNullOrEmpty(r.reply_text);
                r.reply_text = text;
                r.replied_at = DateTime.Now;

                // parent ko khabar
                int pid = Convert.ToInt32(r.parent_id);
                int sid = model.babysitter_id;
                string sitterName = db.Babysitters.Where(b => b.babysitter_id == sid)
                                      .Select(b => b.full_name).FirstOrDefault() ?? "The babysitter";
                if (pid > 0)
                    JobHelper.AddNotice(db, "Parent", pid,
                        edited ? "Babysitter updated her reply" : "Babysitter replied to your review",
                        sitterName + ": \"" + text + "\"", r.hire_id);

                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Reply saved" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Kaam: review ko apni list se chhupana (clear=true) ya wapas lana (clear=false).
        // Review mita'ta nahi, average nahi badalta, parents ko profile par dikhta rehta hai
        // POST /api/Review/Clear?reviewId=5&babysitterId=3&clear=true
        [HttpPost]
        [Route("Clear")]
        public HttpResponseMessage Clear(int reviewId, int babysitterId, bool clear)
        {
            try
            {
                var r = db.Ratings.Find(reviewId);
                if (r == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Review not found");
                if (r.babysitter_id != babysitterId)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "This is not your review.");

                r.is_cleared = clear;
                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { is_cleared = r.is_cleared });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }
    }
}