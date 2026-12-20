using Final_year_1_project_Api.Models;
using Newtonsoft.Json.Linq;
using System;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.Cors;

namespace Final_year_1_project_Api.Controllers
{
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Live")]
    public class LiveController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();
        static readonly HttpClient http = new HttpClient();

        static LiveController()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        // Parent live view maangta hai: Daily par room banao aur link save karo ye DAILY CO K LIE HAI ye sirf daily co k lie hai
        // POST /api/Live/Request?childId=8&parentId=16

        //[HttpPost]
        //[Route("Request")]
        //public async Task<HttpResponseMessage> RequestLive(int childId, int parentId)
        //{
        //    try
        //    {
        //        bool isOwner = db.Children.Any(c => c.child_id == childId && c.parent_id == parentId);
        //        if (!isOwner)
        //            return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

        //        string apiKey = ConfigurationManager.AppSettings["DailyApiKey"];
        //        if (string.IsNullOrWhiteSpace(apiKey))
        //            return Request.CreateResponse(HttpStatusCode.InternalServerError, "Daily API key is not configured");

        //        // is bachay ki purani chalti hui requests band
        //        var old = db.LiveSessions
        //            .Where(l => l.child_id == childId && (l.status == "Requested" || l.status == "Active"))
        //            .ToList();
        //        foreach (var o in old) { o.status = "Ended"; o.ended_at = DateTime.Now; }

        //        string roomName = "babycam-" + childId + "-" + Guid.NewGuid().ToString("N");
        //        long exp = DateTimeOffset.UtcNow.AddMinutes(30).ToUnixTimeSeconds();

        //        var payload = new JObject
        //        {
        //            ["name"] = roomName,
        //            ["privacy"] = "public",
        //            ["properties"] = new JObject
        //            {
        //                ["exp"] = exp,
        //                ["eject_at_room_exp"] = true,
        //                ["max_participants"] = 2,
        //                ["enable_prejoin_ui"] = false,
        //                ["start_video_off"] = false,
        //                ["start_audio_off"] = false
        //            }
        //        };

        //        var req = new HttpRequestMessage(HttpMethod.Post, "https://api.daily.co/v1/rooms");
        //        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        //        req.Content = new StringContent(payload.ToString(), Encoding.UTF8, "application/json");

        //        var res = await http.SendAsync(req);
        //        string body = await res.Content.ReadAsStringAsync();
        //        if (!res.IsSuccessStatusCode)
        //            return Request.CreateResponse(HttpStatusCode.InternalServerError, "Daily error: " + body);

        //        string roomUrl = (string)JObject.Parse(body)["url"];

        //        var live = new LiveSession
        //        {
        //            child_id = childId,
        //            parent_id = parentId,
        //            room_name = roomName,
        //            room_url = roomUrl,
        //            status = "Requested",
        //            requested_at = DateTime.Now
        //        };
        //        db.LiveSessions.Add(live);
        //        db.SaveChanges();

        //        return Request.CreateResponse(HttpStatusCode.OK, new { live_id = live.live_id, room_url = roomUrl });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
        //    }
        //}



        //jo new Room banaya usky lie DailyCO room k lie daily co room rom

        //[HttpPost]
        //[Route("Request")]
        //public HttpResponseMessage RequestLive(int childId, int parentId)
        //{
        //    try
        //    {
        //        bool isOwner = db.Children.Any(c => c.child_id == childId && c.parent_id == parentId);
        //        if (!isOwner)
        //            return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

        //        string roomUrl = ConfigurationManager.AppSettings["DailyRoomUrl"];
        //        if (string.IsNullOrWhiteSpace(roomUrl))
        //            return Request.CreateResponse(HttpStatusCode.InternalServerError, "Room URL is not configured");

        //        var old = db.LiveSessions
        //            .Where(l => l.child_id == childId && (l.status == "Requested" || l.status == "Active"))
        //            .ToList();
        //        foreach (var o in old) { o.status = "Ended"; o.ended_at = DateTime.Now; }

        //        var live = new LiveSession
        //        {
        //            child_id = childId,
        //            parent_id = parentId,
        //            room_name = roomUrl.Substring(roomUrl.LastIndexOf('/') + 1),
        //            room_url = roomUrl,
        //            status = "Requested",
        //            requested_at = DateTime.Now
        //        };
        //        db.LiveSessions.Add(live);
        //        db.SaveChanges();

        //        return Request.CreateResponse(HttpStatusCode.OK, new { live_id = live.live_id, room_url = roomUrl });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
        //    }
        //}




        //Mirotalk k lie 


        [HttpPost]
        [Route("Request")]
        public HttpResponseMessage RequestLive(int childId, int parentId)
        {
            try
            {
                // bool isOwner = db.Children.Any(c => c.child_id == childId && c.parent_id == parentId);

                bool isOwner = CryHelper.CanAccessChild(db, parentId, childId);

                if (!isOwner)
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

                // Purane active/requested sessions ko close karein
                var old = db.LiveSessions
                    .Where(l => l.child_id == childId && (l.status == "Requested" || l.status == "Active"))
                    .ToList();

                foreach (var o in old)
                {
                    o.status = "Ended";
                    o.ended_at = DateTime.Now;
                }

                // Har call ke liye unique MiroTalk room URL generate karein
                //string roomName = $"BabyCam_{childId}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";
                //string roomUrl = $"https://p2p.mirotalk.com/join?room={roomName}&audio=1&video=1&notify=0";


                //string roomName = $"BabyCam_{childId}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";
                //string roomUrl = $"https://p2p.mirotalk.com/join/{roomName}";


                string roomName = $"BabyCam_{childId}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";
                // Auto-join parameters ke sath URL generate karein:
                string roomUrl = $"https://p2p.mirotalk.com/join/{roomName}?name=BabyMonitor&audio=1&video=1&notify=0&datachannel=1";

                var live = new LiveSession
                {
                    child_id = childId,
                    parent_id = parentId,
                    room_name = roomName,
                    room_url = roomUrl,
                    status = "Requested",
                    requested_at = DateTime.Now
                };

                db.LiveSessions.Add(live);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { live_id = live.live_id, room_url = roomUrl });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }






        // Monitor phone har 5 second mein poochta hai: kya live maangi gayi hai?
        // GET /api/Live/Pending?childId=8
        [HttpGet]
        [Route("Pending")]
        public HttpResponseMessage Pending(int childId)
        {
            try
            {
                var cutoff = DateTime.Now.AddMinutes(-2);   // 2 minute se purani request ignore
                var live = db.LiveSessions
                    .Where(l => l.child_id == childId && l.status == "Requested" && l.requested_at > cutoff)
                    .OrderByDescending(l => l.requested_at)
                    .Select(l => new { l.live_id, l.room_url })
                    .FirstOrDefault();

                if (live == null)
                    return Request.CreateResponse(HttpStatusCode.OK, new { requested = false });

                return Request.CreateResponse(HttpStatusCode.OK, new { requested = true, live_id = live.live_id, room_url = live.room_url });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // Monitor phone ne room join kar liya
        // POST /api/Live/Joined?liveId=3
        [HttpPost]
        [Route("Joined")]
        public HttpResponseMessage Joined(int liveId)
        {
            try
            {
                var l = db.LiveSessions.Find(liveId);
                if (l == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Live session not found");

                if (l.status == "Requested")
                {
                    l.status = "Active";
                    l.joined_at = DateTime.Now;
                    db.SaveChanges();
                }
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Joined" });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // Dono taraf status dekhne ke liye
        // GET /api/Live/Status?liveId=3
        [HttpGet]
        [Route("Status")]
        public HttpResponseMessage Status(int liveId)
        {
            try
            {
                var l = db.LiveSessions.Find(liveId);
                if (l == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Live session not found");

                // room 30 minute mein expire hota hai, 35 minute baad khud Ended
                if (l.status != "Ended" && l.requested_at < DateTime.Now.AddMinutes(-35))
                {
                    l.status = "Ended";
                    l.ended_at = DateTime.Now;
                    db.SaveChanges();
                }
                return Request.CreateResponse(HttpStatusCode.OK, new { status = l.status });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // Parent ne call khatam ki
        // POST /api/Live/End?liveId=3
        [HttpPost]
        [Route("End")]
        public HttpResponseMessage End(int liveId)
        {
            try
            {
                var l = db.LiveSessions.Find(liveId);
                if (l == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Live session not found");

                if (l.status != "Ended")
                {
                    l.status = "Ended";
                    l.ended_at = DateTime.Now;
                    db.SaveChanges();
                }
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Ended" });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }
    }
}