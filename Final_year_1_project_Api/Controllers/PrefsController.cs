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
    [RoutePrefix("api/Prefs")]
    public class PrefsController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        // Babysitters ke cards, search ke result jaisi shakal. Koi review nahi = 5.0 (nayi babysitter)
        Dictionary<int, object> BuildCards(List<int> ids)
        {
            var result = new Dictionary<int, object>();
            if (ids.Count == 0) return result;

            var sitters = db.Babysitters.Where(b => ids.Contains(b.babysitter_id)).ToList();
            var ratings = db.Ratings.Where(r => ids.Contains((int)r.babysitter_id)).ToList();

            foreach (var b in sitters)
            {
                var mine = ratings.Where(r => r.babysitter_id == b.babysitter_id).ToList();
                int count = mine.Count;
                double avg = count == 0 ? 5.0 : Math.Round(mine.Average(r => Convert.ToDouble(r.rating1)), 1);

                result[b.babysitter_id] = new
                {
                    b.babysitter_id,
                    b.full_name,
                    b.charges,
                    b.experience,
                    b.picture,
                    b.city,
                    b.phone_no,
                    b.gender,
                    b.age,
                    AvgRating = avg,
                    review_count = count,
                    is_new = count == 0
                };
            }
            return result;
        }



        // ye kaam is lie taa k parent tab fav mein add kr saky babysitter ko jab job complete ho jaye ,JobHistory screen se
        bool HasWorked(int parentId, int babysitterId)
        {
            var owners = CryHelper.FamilyOwnerIds(db, parentId);
            return db.Hires.Any(h => h.babysitter_id == babysitterId && h.status == "Completed" &&
                                     h.parent_id != null && owners.Contains(h.parent_id.Value));
        }

        string StatusText(int babysitterId)
        {
            bool onBreak = db.Babysitters.Where(b => b.babysitter_id == babysitterId).Select(b => b.on_break).FirstOrDefault();
            if (onBreak) return "On a break";


            if (db.Hires.Any(h => h.babysitter_id == babysitterId && h.status == "InProgress"))
                return "On a job right now";

            DateTime today = DateTime.Today;
            DateTime? next = db.Hires
                .Where(h => h.babysitter_id == babysitterId && h.status == "Accepted" && h.date >= today)
                .OrderBy(h => h.date)
                .Select(h => (DateTime?)h.date)
                .FirstOrDefault();

            return next.HasValue ? "Booked on " + next.Value.ToString("dd MMM") : "Free";
        }


        // Recommendation remove karny k lie agar parent ko babysitter book nai karna tou .. .

        // POST /api/Prefs/InboxRemove?id=4&parentId=20
        [HttpPost]
        [Route("InboxRemove")]
        public HttpResponseMessage InboxRemove(int id, int parentId)
        {
            try
            {
                var r = db.BabysitterRecommendations.FirstOrDefault(x => x.id == id && x.to_parent_id == parentId);
                if (r == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Recommendation not found");

                db.BabysitterRecommendations.Remove(r);
                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Removed" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // ---------------- Favourites ----------------

        // POST /api/Prefs/FavAdd?parentId=16&babysitterId=3
        [HttpPost]
        [Route("FavAdd")]
        public HttpResponseMessage FavAdd(int parentId, int babysitterId)
        {
            try
            {
                if (!db.Babysitters.Any(b => b.babysitter_id == babysitterId))
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Babysitter not found");

                // ye kaam is lie taa k parent tab fav mein add kr saky babysitter ko jab job complete ho jaye
                if (!HasWorked(parentId, babysitterId))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "You can add a babysitter to favourites after you complete a job with her.");

                // block aur favourite ek saath nahi
                var blocked = db.BlockedBabysitters.FirstOrDefault(x => x.parent_id == parentId && x.babysitter_id == babysitterId);
                if (blocked != null) db.BlockedBabysitters.Remove(blocked);

                if (!db.FavouriteBabysitters.Any(f => f.parent_id == parentId && f.babysitter_id == babysitterId))
                    db.FavouriteBabysitters.Add(new FavouriteBabysitter { parent_id = parentId, babysitter_id = babysitterId, created_at = DateTime.Now });

                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Added to favourites" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // POST /api/Prefs/FavRemove?parentId=16&babysitterId=3
        [HttpPost]
        [Route("FavRemove")]
        public HttpResponseMessage FavRemove(int parentId, int babysitterId)
        {
            try
            {
                var f = db.FavouriteBabysitters.FirstOrDefault(x => x.parent_id == parentId && x.babysitter_id == babysitterId);
                if (f != null) { db.FavouriteBabysitters.Remove(f); db.SaveChanges(); }
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Removed" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // Sirf ids (dil ka nishan aur search ki tarteeb ke liye)
        // GET /api/Prefs/FavIds?parentId=16
        [HttpGet]
        [Route("FavIds")]
        public HttpResponseMessage FavIds(int parentId)
        {
            try
            {
                var ids = db.FavouriteBabysitters.Where(f => f.parent_id == parentId).Select(f => f.babysitter_id).ToList();
                return Request.CreateResponse(HttpStatusCode.OK, ids);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        //// GET /api/Prefs/Favourites?parentId=16
        //[HttpGet]
        //[Route("Favourites")]
        //public HttpResponseMessage Favourites(int parentId)
        //{
        //    try
        //    {
        //        var ids = db.FavouriteBabysitters.Where(f => f.parent_id == parentId)
        //                    .OrderByDescending(f => f.created_at).Select(f => f.babysitter_id).ToList();
        //        var cards = BuildCards(ids);
        //        return Request.CreateResponse(HttpStatusCode.OK, ids.Where(cards.ContainsKey).Select(id => cards[id]).ToList());
        //    }
        //    catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        //}


        // GET /api/Prefs/Favourites?parentId=16
        [HttpGet]
        [Route("Favourites")]
        public HttpResponseMessage Favourites(int parentId)
        {
            try
            {
                var ids = db.FavouriteBabysitters.Where(f => f.parent_id == parentId)
                            .OrderByDescending(f => f.created_at).Select(f => f.babysitter_id).ToList();
                var cards = BuildCards(ids);

                var list = new List<object>();
                foreach (int id in ids)
                {
                    if (!cards.ContainsKey(id)) continue;
                    list.Add(new { sitter = cards[id], status = StatusText(id) });
                }
                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // ---------------- Block ----------------

        // POST /api/Prefs/Block?parentId=16&babysitterId=3
        [HttpPost]
        [Route("Block")]
        public HttpResponseMessage Block(int parentId, int babysitterId)
        {
            try
            {
                if (!db.Babysitters.Any(b => b.babysitter_id == babysitterId))
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Babysitter not found");

                // ye wala kaam is lie add kia taa k parent babysitter ko job complete hony k baad block kar saky,agr usko kaam na psnd aye
                if (!HasWorked(parentId, babysitterId))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "You can block a babysitter after you complete a job with her.");

                var fav = db.FavouriteBabysitters.FirstOrDefault(x => x.parent_id == parentId && x.babysitter_id == babysitterId);
                if (fav != null) db.FavouriteBabysitters.Remove(fav);

                if (!db.BlockedBabysitters.Any(x => x.parent_id == parentId && x.babysitter_id == babysitterId))
                    db.BlockedBabysitters.Add(new BlockedBabysitter { parent_id = parentId, babysitter_id = babysitterId, created_at = DateTime.Now });

                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Blocked" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // POST /api/Prefs/Unblock?parentId=16&babysitterId=3
        [HttpPost]
        [Route("Unblock")]
        public HttpResponseMessage Unblock(int parentId, int babysitterId)
        {
            try
            {
                var x = db.BlockedBabysitters.FirstOrDefault(b => b.parent_id == parentId && b.babysitter_id == babysitterId);
                if (x != null) { db.BlockedBabysitters.Remove(x); db.SaveChanges(); }
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Unblocked" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // GET /api/Prefs/Blocked?parentId=16
        [HttpGet]
        [Route("Blocked")]
        public HttpResponseMessage Blocked(int parentId)
        {
            try
            {
                var ids = db.BlockedBabysitters.Where(b => b.parent_id == parentId)
                            .OrderByDescending(b => b.created_at).Select(b => b.babysitter_id).ToList();
                var cards = BuildCards(ids);
                return Request.CreateResponse(HttpStatusCode.OK, ids.Where(cards.ContainsKey).Select(id => cards[id]).ToList());
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // ---------------- Jin ke saath kaam ho chuka (Hire again ke liye) ----------------

        // GET /api/Prefs/PastSitters?parentId=16
        [HttpGet]
        [Route("PastSitters")]
        public HttpResponseMessage PastSitters(int parentId)
        {
            try
            {
                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                var jobs = db.Hires
                    .Where(h => h.status == "Completed" && h.parent_id != null && owners.Contains(h.parent_id.Value))
                    .Select(h => new { h.babysitter_id, h.date, h.start_time, h.end_time, h.child_id })
                    .ToList();

                var ids = jobs.Select(j => Convert.ToInt32(j.babysitter_id)).Distinct().ToList();
                var cards = BuildCards(ids);

                var list = new List<object>();
                foreach (int id in ids)
                {
                    if (!cards.ContainsKey(id)) continue;
                    var mine = jobs.Where(j => Convert.ToInt32(j.babysitter_id) == id).OrderByDescending(j => j.date).ToList();
                    var last = mine.First();
                    list.Add(new
                    {
                        sitter = cards[id],
                        jobs_together = mine.Count,
                        last_date = last.date,
                        last_start = last.start_time.ToString(),
                        last_end = last.end_time.ToString(),
                        last_child_id = last.child_id
                    });
                }
                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // ---------------- Reviews ----------------

        // GET /api/Prefs/Reviews?babysitterId=3
        [HttpGet]
        [Route("Reviews")]
        public HttpResponseMessage Reviews(int babysitterId)
        {
            try
            {
                var all = db.Ratings.Where(r => r.babysitter_id == babysitterId).ToList();
                int count = all.Count;
                double avg = count == 0 ? 5.0 : Math.Round(all.Average(r => Convert.ToDouble(r.rating1)), 1);

                var latest = all.OrderByDescending(r => r.rated_at).Take(50).ToList();
                var parentIds = latest.Select(r => Convert.ToInt32(r.parent_id)).Distinct().ToList();
                var names = db.Parents.Where(p => parentIds.Contains(p.parent_id)).ToDictionary(p => p.parent_id, p => p.full_name);

                var reviews = latest.Select(r =>
                {
                    int pid = Convert.ToInt32(r.parent_id);
                    return new
                    {
                        rating = Convert.ToInt32(r.rating1),
                        r.comment,
                        r.rated_at,
                        r.reply_text,
                        parent_name = names.ContainsKey(pid) ? names[pid] : "Parent"
                    };
                }).ToList();

                int recommendedBy = db.BabysitterRecommendations
                    .Where(r => r.babysitter_id == babysitterId)
                    .Select(r => r.from_parent_id).Distinct().Count();

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    avg = avg,
                    count = count,
                    is_new = count == 0,
                    recommended_by = recommendedBy,
                    reviews = reviews
                });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // ---------------- Recommend ----------------

        // POST /api/Prefs/Recommend?fromParentId=16&toEmail=other@gmail.com&babysitterId=3&message=Very good
        [HttpPost]
        [Route("Recommend")]
        public HttpResponseMessage Recommend(int fromParentId, string toEmail, int babysitterId, string message = "")
        {
            try
            {
                toEmail = (toEmail ?? "").Trim().ToLower();
                var to = db.Parents.FirstOrDefault(p => p.email.ToLower() == toEmail);
                if (to == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "No parent account with this email.");
                if (to.parent_id == fromParentId)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "You cannot recommend to yourself.");

                var owners = CryHelper.FamilyOwnerIds(db, fromParentId);
                bool worked = db.Hires.Any(h => h.babysitter_id == babysitterId && h.status == "Completed" &&
                                                h.parent_id != null && owners.Contains(h.parent_id.Value));
                if (!worked)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "You can only recommend a babysitter you have completed a job with.");

                if (db.BabysitterRecommendations.Any(r => r.from_parent_id == fromParentId &&
                                                          r.to_parent_id == to.parent_id && r.babysitter_id == babysitterId))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "You already recommended this babysitter to them.");

                message = (message ?? "").Trim();
                if (message.Length > 200) message = message.Substring(0, 200);

                db.BabysitterRecommendations.Add(new BabysitterRecommendation
                {
                    from_parent_id = fromParentId,
                    to_parent_id = to.parent_id,
                    babysitter_id = babysitterId,
                    message = message,
                    created_at = DateTime.Now,
                    seen = false
                });
                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Recommendation sent to " + to.full_name });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // GET /api/Prefs/Inbox?parentId=20
        [HttpGet]
        [Route("Inbox")]
        public HttpResponseMessage Inbox(int parentId)
        {
            try
            {
                var recs = db.BabysitterRecommendations.Where(r => r.to_parent_id == parentId)
                             .OrderByDescending(r => r.created_at).ToList();
                var cards = BuildCards(recs.Select(r => r.babysitter_id).Distinct().ToList());
                var fromIds = recs.Select(r => r.from_parent_id).Distinct().ToList();
                var names = db.Parents.Where(p => fromIds.Contains(p.parent_id)).ToDictionary(p => p.parent_id, p => p.full_name);

                var list = recs.Select(r => new
                {
                    r.id,
                    r.message,
                    r.created_at,
                    r.seen,
                    from_name = names.ContainsKey(r.from_parent_id) ? names[r.from_parent_id] : "A parent",
                    sitter = cards.ContainsKey(r.babysitter_id) ? cards[r.babysitter_id] : null
                }).ToList();
                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // POST /api/Prefs/InboxSeen?id=4
        [HttpPost]
        [Route("InboxSeen")]
        public HttpResponseMessage InboxSeen(int id)
        {
            try
            {
                var r = db.BabysitterRecommendations.Find(id);
                if (r != null && !r.seen) { r.seen = true; db.SaveChanges(); }
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "OK" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }


        //Profile screen ko ek hi call mein pata chal jata hai ke favourite hai, block hai, aur kya aap ne is ke saath kaam kiya (Recommend ka button tabhi dikhega):

        // GET /api/Prefs/Status?parentId=16&babysitterId=3
        [HttpGet]
        [Route("Status")]
        public HttpResponseMessage Status(int parentId, int babysitterId)
        {
            try
            {
                bool fav = db.FavouriteBabysitters.Any(f => f.parent_id == parentId && f.babysitter_id == babysitterId);
                bool blocked = db.BlockedBabysitters.Any(b => b.parent_id == parentId && b.babysitter_id == babysitterId);

                var owners = CryHelper.FamilyOwnerIds(db, parentId);
                bool worked = db.Hires.Any(h => h.babysitter_id == babysitterId && h.status == "Completed" &&
                                                h.parent_id != null && owners.Contains(h.parent_id.Value));

                return Request.CreateResponse(HttpStatusCode.OK, new { is_favourite = fav, is_blocked = blocked, has_worked = worked });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }


        // JOB HISTORY SE HIRE AGAIN K LIE
        // GET /api/Prefs/Card?babysitterId=3
        [HttpGet]
        [Route("Card")]
        public HttpResponseMessage Card(int babysitterId)
        {
            try
            {
                var cards = BuildCards(new List<int> { babysitterId });
                if (!cards.ContainsKey(babysitterId))
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Babysitter not found");
                return Request.CreateResponse(HttpStatusCode.OK, cards[babysitterId]);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }
    }

    }