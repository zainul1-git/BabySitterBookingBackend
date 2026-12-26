using Final_year_1_project_Api.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Cors;
using System.IO;
using System.Web;

namespace Final_year_1_project_Api.Controllers
{
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Auth")] // <--- YE LINE MISSING THI (Iske baghair URL kaam nahi karega)

    public class AuthController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        // Register Function
        [HttpPost]
        //   [Route("CreateParent")]
        public HttpResponseMessage CreateParent(Parent parent)
        {
            try
            {
                if (parent == null)
                {
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");
                }

                db.Parents.Add(parent);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, true);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }//createParent

        //[HttpPost]
        //public HttpResponseMessage CreateBabySitter(Babysitter babysitter)
        //{
        //    try
        //    {
        //        if (babysitter == null)
        //        {
        //            return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");
        //        }

        //        db.Babysitters.Add(babysitter);
        //        db.SaveChanges();

        //        return Request.CreateResponse(HttpStatusCode.OK, true);
        //    }
        //    catch (Exception ex)
        //    {
        //        var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
        //        return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
        //    }
        //}
        //createBabySitter fnt

        [HttpPost]
        public HttpResponseMessage CreateBabySitter(Babysitter babysitter)
        {
            try
            {
                if (babysitter == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");

                // child ki gender ki pasand: khali ya ghalat ho to Any
                string pref = (babysitter.child_gender_pref ?? "").Trim();
                if (pref != "Male" && pref != "Female") pref = "Any";
                babysitter.child_gender_pref = pref;

                // umar ki hadd
                int? mn = babysitter.min_child_age;
                int? mx = babysitter.max_child_age;
                if (mn.HasValue && mx.HasValue && mn.Value > mx.Value)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Minimum child age cannot be more than the maximum.");

                db.Babysitters.Add(babysitter);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, true);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }




        // GET /api/Auth/GetChildPreference?babysitterId=3
        [HttpGet]
        [Route("GetChildPreference")]
        public IHttpActionResult GetChildPreference(int babysitterId)
        {
            try
            {
                var b = db.Babysitters.Where(x => x.babysitter_id == babysitterId)
                    .Select(x => new { x.min_child_age, x.max_child_age, x.child_gender_pref }).FirstOrDefault();
                if (b == null) return NotFound();
                return Ok(new { min_age = b.min_child_age, max_age = b.max_child_age, gender = b.child_gender_pref ?? "Any" });
            }
            catch (Exception ex) { return InternalServerError(ex); }
        }

        // POST /api/Auth/SetChildPreference?babysitterId=3&minAge=0&maxAge=5&gender=Any
        [HttpPost]
        [Route("SetChildPreference")]
        public IHttpActionResult SetChildPreference(int babysitterId, int minAge, int maxAge, string gender)
        {
            try
            {
                if (gender != "Any" && gender != "Male" && gender != "Female")
                    return BadRequest("Gender must be Any, Male or Female.");
                if (minAge < 0 || maxAge > 17 || minAge > maxAge)
                    return BadRequest("Check the ages: minimum cannot be more than maximum, and maximum is 17.");

                var b = db.Babysitters.Find(babysitterId);
                if (b == null) return NotFound();

                b.min_child_age = minAge;
                b.max_child_age = maxAge;
                b.child_gender_pref = gender;
                db.SaveChanges();
                return Ok(new { message = "Saved" });
            }
            catch (Exception ex) { return InternalServerError(ex); }
        }

        [HttpPost]
        [Route("UploadImage")]
        public HttpResponseMessage UploadImage(UploadImageModel model)
        {
            try
            {
                if (model == null || string.IsNullOrEmpty(model.base64Image))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "No image data");

                // agar "data:image/jpeg;base64,...." prefix ho to hata do
                string base64Data = model.base64Image;
                if (base64Data.Contains(","))
                    base64Data = base64Data.Substring(base64Data.IndexOf(",") + 1);

                byte[] imageBytes = Convert.FromBase64String(base64Data);

                string fileName = $"{Guid.NewGuid()}.jpg";
                string folderPath = HttpContext.Current.Server.MapPath("~/Images");

                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                string filePath = Path.Combine(folderPath, fileName);
                File.WriteAllBytes(filePath, imageBytes);

                return Request.CreateResponse(HttpStatusCode.OK, new { fileName = fileName });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }





        [HttpPost]
        public HttpResponseMessage CreateChildProfileParentSide(Child child)
        {
            try
            {
                if (child == null)
                {
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");
                }

                db.Children.Add(child);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, true);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }//createBabySitter fnt





        // for POSTMAN

        //        {
        //  "parent_id": 1,
        //  "name": "Ali",
        //  "age": 5,
        //  "date_of_birth": "2020-05-01",
        //  "gender": "Male",
        //  "guardian_details": "Ahmed Khan",
        //  "guardian_contact": "03001234567",
        //  "relation": "Father",
        //  "picture": ""
        //}




        


        // Parent ke saare children ki list (multiple children support)
        [HttpGet]
        [Route("GetChildrenByParent")]
        public HttpResponseMessage GetChildrenByParent(int parentId)
        {
            try
            {
                //Link parnter sarry wo kaam kar saky jo main acc parent karta hai, hire , alerts dekh saky, FeedClips dekh saky
                var ownerIds = CryHelper.FamilyOwnerIds(db, parentId); //for partner link k link partner main parnter ka bachy ka sab access kar saky

                var children = db.Children
                     //.Where(c => c.parent_id == parentId)
                     .Where(c => c.parent_id != null && ownerIds.Contains(c.parent_id.Value))

                    .Select(c => new
                    {
                        c.child_id,
                        c.parent_id,
                        c.name,
                        c.age,
                        c.date_of_birth,
                        c.gender,
                        c.guardian_details,
                        c.guardian_contact,
                        c.relation,
                        c.picture
                    })
                    .ToList();

                return Request.CreateResponse(HttpStatusCode.OK, children);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }

        // Ek specific child ki detail (babysitter ke "View Child Profile" ke liye)
        [HttpGet]
        [Route("GetChildById")]
        public HttpResponseMessage GetChildById(int childId)
        {
            try
            {
                var child = db.Children
                    .Where(c => c.child_id == childId)
                    .Select(c => new
                    {
                        c.child_id,
                        c.parent_id,
                        c.name,
                        c.age,
                        c.date_of_birth,
                        c.gender,
                        c.guardian_details,
                        c.guardian_contact,
                        c.relation,
                        c.picture,
                        parent_name = db.Parents.Where(p => p.parent_id == c.parent_id).Select(p => p.full_name).FirstOrDefault(),
                        parent_phone = db.Parents.Where(p => p.parent_id == c.parent_id).Select(p => p.phone_no).FirstOrDefault()
                    })
                    .FirstOrDefault();

                if (child == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Child not found");

                return Request.CreateResponse(HttpStatusCode.OK, child);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }











        // Login Function
        //    [HttpGet]
        //    [Route("Login")]
        //    public HttpResponseMessage Login(String email, String password)
        //    {
        //        try
        //        {
        //            //    var parent = db.Parents.Where(pa => pa.email == email && pa.password == password)
        //            //         .Select(p => new
        //            //         {
        //            //             p.parent_id,
        //            //             p.full_name,
        //            //             p.email,
        //            //             p.password,
        //            //             p.cnic,
        //            //             p.phone_no,
        //            //             p.address
        //            //         }).FirstOrDefault();

        //            //    if (parent == null)
        //            //        return Request.CreateResponse(HttpStatusCode.NoContent);

        //            //    return Request.CreateResponse(HttpStatusCode.OK, parent);
        //            //}
        //            //catch (Exception ex)
        //            //{
        //            //    return Request.CreateResponse(HttpStatusCode.InternalServerError, ex.Message);
        //            //}



        //            var parent = db.Parents
        //        .Where(p => p.email == email && p.password == password)
        //        .Select(p => new
        //        {
        //            role = "parent",
        //            user = new
        //            {
        //                p.parent_id,
        //                p.full_name,
        //                p.email,
        //                p.cnic,
        //                p.phone_no,
        //                p.address
        //            }
        //        })
        //        .FirstOrDefault();

        //            if (parent != null)
        //            {
        //                return Request.CreateResponse(HttpStatusCode.OK, parent);
        //            }

        //            // 🔹 Check Babysitter
        //            var sitter = db.Babysitters
        //                .Where(s => s.email == email && s.password == password)
        //                .Select(s => new
        //                {
        //                    role = "babysitter",
        //                    user = new
        //                    {
        //                        s.babysitter_id,
        //                        s.full_name,
        //                        s.email,
        //                        s.phone_no,
        //                        s.gender,
        //                        s.experience,
        //                        s.age,
        //                        s.city,
        //                        s.address,
        //                        s.min_child_age,
        //                        s.max_child_age,
        //                        s.charges,
        //                        s.picture
        //                    }
        //                })
        //                .FirstOrDefault();

        //            if (sitter != null)
        //            {
        //                return Request.CreateResponse(HttpStatusCode.OK, sitter);
        //            }

        //            // ❌ No user found
        //            return Request.CreateResponse(HttpStatusCode.NoContent);
        //        }
        //        catch (Exception ex)
        //        {
        //            return Request.CreateResponse(HttpStatusCode.InternalServerError, ex.Message);
        //        }
        //    }
        //}
        // }


        [HttpGet]
        [Route("Login")]
        public HttpResponseMessage Login(String email, String password, String role)
        {
            try
            {
                // 🔹 Parent login
                if (role == "parent")
                {
                    var parent = db.Parents
                        .Where(p => p.email == email && p.password == password)
                        .Select(p => new
                        {
                            role = "parent",
                            user = new
                            {
                                p.parent_id,
                                p.full_name,
                                p.email,
                                p.cnic,
                                p.phone_no,
                                p.address
                            }
                        })
                        .FirstOrDefault();

                    if (parent != null)
                        return Request.CreateResponse(HttpStatusCode.OK, parent);
                }

                // 🔹 Babysitter login
                else if (role == "babysitter")
                {
                    var sitter = db.Babysitters
                        .Where(s => s.email == email && s.password == password)
                        .Select(s => new
                        {
                            role = "babysitter",
                            user = new
                            {
                                s.babysitter_id,
                                s.full_name,
                                s.email,
                                s.cnic,
                                s.phone_no,
                                s.gender,
                                s.experience,
                                s.age,
                                s.city,
                                s.address,
                                s.min_child_age,
                                s.max_child_age,
                                s.charges,
                                s.picture

                            }
                        })
                        .FirstOrDefault();

                    if (sitter != null)
                        return Request.CreateResponse(HttpStatusCode.OK, sitter);
                }

                return Request.CreateResponse(HttpStatusCode.NoContent);
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, ex.Message);
            }
        }







        //        [HttpGet]
        //        [Route("SearchBabysitters")]
        //        public IHttpActionResult SearchBabysitters(
        //    string city,
        //    string availabilityType,
        //    DateTime startDate,
        //    DateTime endDate,
        //    string days,
        //    TimeSpan startTime,
        //    TimeSpan endTime,
        //    int rating = 0
        //)
        //        {
        //            var sitters = db.Babysitters
        //                .Where(b => b.city.ToLower() == city.ToLower())
        //                .Select(b => new
        //                {
        //                    b.babysitter_id,
        //                    b.full_name,
        //                    b.charges,
        //                    b.experience,
        //                    b.picture,

        //                    Rating = db.Ratings
        //                        .Where(r => r.babysitter_id == b.babysitter_id)
        //                        .Average(r => (decimal?)r.rating1) ?? 0
        //                })
        //                .ToList();

        //            // 🔥 Rating Filter
        //            if (rating > 0)
        //            {
        //                sitters = sitters.Where(s => s.Rating >= rating).ToList();
        //            }

        //            return Ok(sitters); //http://localhost:5001/api/Auth/SearchBabysitters?city=Rawalpindi&availabilityType=oneDay&startDate=2026-04-25&endDate=2026-04-25&days=&startTime=08:00:00&endTime=12:00:00&rating=0
        //        }
        //    }














        //        [HttpGet]
        //        [Route("SearchBabysitters")]
        //        public IHttpActionResult SearchBabysitters(
        //    string city,
        //    string availabilityType,
        //    DateTime startDate,
        //    DateTime endDate,
        //    string days,
        //    TimeSpan startTime,
        //    TimeSpan endTime,
        //    int rating = 0
        //)
        //        {
        //            try
        //            {
        //                var selectedDays = string.IsNullOrEmpty(days)
        //                    ? new List<string>()
        //                    : days.Split(',').ToList();

        //                // 🔹 Day of week from startDate (e.g., Monday, Tuesday)
        //                string targetDay = startDate.ToString("ddd"); // Mon, Tue, Wed format
        //                string targetDayFull = startDate.DayOfWeek.ToString(); // Monday, Tuesday

        //                // 🔹 Base query: filter by city
        //                var query = db.Babysitters.AsQueryable();
        //                query = query.Where(b => b.city.ToLower() == city.ToLower());

        //                // 🔹 Apply schedule matching based on availabilityType
        //                if (availabilityType == "oneDay")
        //                {
        //                    // Sirf ek specific day check karo (startDate wala day)
        //                    query = query.Where(b => b.Schedules.Any(s =>
        //                        s.day == targetDayFull &&  // e.g., "Monday"
        //                        s.start_time <= startTime &&
        //                        s.end_time >= endTime
        //                    ));
        //                }
        //                else if (availabilityType == "repeat")
        //                {
        //                    // Multiple days check karo (selectedDays array)
        //                    if (selectedDays.Any())
        //                    {
        //                        query = query.Where(b => b.Schedules.Any(s =>
        //                            selectedDays.Contains(s.day) &&  // e.g., "Mon" ya "Monday"
        //                            s.start_time <= startTime &&
        //                            s.end_time >= endTime
        //                        ));
        //                    }
        //                }

        //                // 🔹 Get results with rating
        //                var sitters = query
        //                    .Select(b => new
        //                    {
        //                        b.babysitter_id,
        //                        b.full_name,
        //                        b.charges,
        //                        b.experience,
        //                        b.picture,
        //                        b.city,
        //                        b.phone_no,
        //                        b.gender,
        //                        b.age,

        //                        AvgRating = db.Ratings
        //                            .Where(r => r.babysitter_id == b.babysitter_id)
        //                            .Average(r => (decimal?)r.rating1) ?? 0
        //                    })
        //                    .ToList();

        //                // 🔹 Apply rating filter
        //                if (rating > 0)
        //                {
        //                    sitters = sitters.Where(s => s.AvgRating >= rating).ToList();
        //                }

        //                return Ok(sitters);
        //            }
        //            catch (Exception ex)
        //            {
        //                return InternalServerError(ex);
        //            }
        //        }














        // Ye waali CORRECT HAI MAP USE KARNY SE PEHLE YE WAALI USE KAR RAHA THA


        //    [HttpGet]
        //    [Route("SearchBabysitters")]
        //    public IHttpActionResult SearchBabysitters(
        //string city,
        //string availabilityType,
        //DateTime startDate,
        //DateTime endDate,
        //string days,
        //TimeSpan startTime,
        //TimeSpan endTime,
        //int rating = 0)
        //    {
        //        try
        //        {
        //            var selectedDays = string.IsNullOrEmpty(days)
        //                ? new List<string>()
        //                : days.Split(',').ToList();

        //            // 🔥 Day of week from startDate
        //            string targetDayFull = startDate.DayOfWeek.ToString(); // "Monday"
        //            string targetDayShort = startDate.ToString("ddd"); // "Mon"

        //            // 🔥 Base query: filter by city
        //            var query = db.Babysitters.Where(b => b.city.ToLower() == city.ToLower());

        //            // 🔥 Apply schedule matching
        //            if (availabilityType == "oneDay")
        //            {
        //                // Sirf ek specific day check karo
        //                query = query.Where(b => b.Schedules.Any(s =>
        //                    (s.day == targetDayFull || s.day == targetDayShort) &&  // Dono formats check karo
        //                    s.start_time <= startTime &&
        //                    s.end_time >= endTime
        //                ));
        //            }
        //            else if (availabilityType == "repeat")
        //            {
        //                if (selectedDays.Any())
        //                {
        //                    query = query.Where(b => b.Schedules.Any(s =>
        //                        selectedDays.Contains(s.day) &&
        //                        s.start_time <= startTime &&
        //                        s.end_time >= endTime
        //                    ));
        //                }
        //            }

        //            // 🔹 Get results with rating
        //            var sitters = query
        //                .Select(b => new
        //                {
        //                    b.babysitter_id,
        //                    b.full_name,
        //                    b.charges,
        //                    b.experience,
        //                    b.picture,
        //                    b.city,
        //                    b.phone_no,
        //                    b.gender,
        //                    b.age,
        //                    AvgRating = db.Ratings
        //                        .Where(r => r.babysitter_id == b.babysitter_id)
        //                        .Average(r => (decimal?)r.rating1) ?? 0
        //                })
        //                .ToList();

        //            // 🔹 Apply rating filter
        //            if (rating > 0)
        //            {
        //                sitters = sitters.Where(s => s.AvgRating >= rating).ToList();
        //            }

        //            // 🔥 Agar ab bhi result nahi aata to saare babysitters without schedule match dikhao
        //            if (sitters.Count == 0 && rating == 0)
        //            {
        //                // Fallback: Sirf city ke basis pe babysitters dikhao
        //                var fallbackSitters = db.Babysitters
        //                    .Where(b => b.city.ToLower() == city.ToLower())
        //                    .Select(b => new
        //                    {
        //                        b.babysitter_id,
        //                        b.full_name,
        //                        b.charges,
        //                        b.experience,
        //                        b.picture,
        //                        b.city,
        //                        b.phone_no,
        //                        b.gender,
        //                        b.age,
        //                        AvgRating = db.Ratings
        //                            .Where(r => r.babysitter_id == b.babysitter_id)
        //                            .Average(r => (decimal?)r.rating1) ?? 0,
        //                        Message = "Schedule not found, showing all babysitters"
        //                    })
        //                    .ToList();

        //                return Ok(fallbackSitters);
        //            }

        //            return Ok(sitters);
        //        }
        //        catch (Exception ex)
        //        {
        //            return InternalServerError(ex);
        //        }
        //    }
        //http://192.168.100.16:5001/api/Auth/SearchBabysitters?city=Rawalpindi&availabilityType=oneDay&startDate=2026-05-10&endDate=2026-05-10&days=&startTime=09:00:00&endTime=17:00:00&rating=0
        //http://192.168.100.16:5001/api/Auth/SearchBabysitters?city=Karachi&availabilityType=oneDay&startDate=2026-05-4&endDate=2026-05-4&days=&startTime=08:00:00.0000000&endTime=10:00:00.0000000&rating=0









        // ye MAP wala hai code 

        //    [HttpGet]
        //    [Route("SearchBabysitters")]
        //    public IHttpActionResult SearchBabysitters(
        //string city,
        //string availabilityType,
        //DateTime startDate,
        //DateTime endDate,
        //string days,
        //TimeSpan startTime,
        //TimeSpan endTime,
        //int rating = 0,
        //double? parentLat = null,     // 🔥 NEW
        //double? parentLng = null)     // 🔥 NEW
        //    {
        //        try
        //        {
        //            var selectedDays = string.IsNullOrEmpty(days)
        //                ? new List<string>()
        //                : days.Split(',').ToList();

        //            string targetDayFull = startDate.DayOfWeek.ToString();
        //            string targetDayShort = startDate.ToString("ddd");

        //            var query = db.Babysitters.Where(b => b.city.ToLower() == city.ToLower());

        //            if (availabilityType == "oneDay")
        //            {
        //                query = query.Where(b => b.Schedules.Any(s =>
        //                    (s.day == targetDayFull || s.day == targetDayShort) &&
        //                    s.start_time <= startTime &&
        //                    s.end_time >= endTime
        //                ));
        //            }
        //            else if (availabilityType == "repeat")
        //            {
        //                if (selectedDays.Any())
        //                {
        //                    query = query.Where(b => b.Schedules.Any(s =>
        //                        selectedDays.Contains(s.day) &&
        //                        s.start_time <= startTime &&
        //                        s.end_time >= endTime
        //                    ));
        //                }
        //            }

        //            var sitters = query
        //                .Select(b => new
        //                {
        //                    b.babysitter_id,
        //                    b.full_name,
        //                    b.charges,
        //                    b.experience,
        //                    b.picture,
        //                    b.city,
        //                    b.phone_no,
        //                    b.gender,
        //                    b.age,
        //                    b.latitude,      // 🔥 NEW
        //                    b.longitude,     // 🔥 NEW
        //                    b.radius_km,     // 🔥 NEW
        //                    AvgRating = db.Ratings
        //                        .Where(r => r.babysitter_id == b.babysitter_id)
        //                        .Average(r => (decimal?)r.rating1) ?? 0
        //                })
        //                .ToList();

        //            if (rating > 0)
        //            {
        //                sitters = sitters.Where(s => s.AvgRating >= rating).ToList();
        //            }

        //            // 🔥 NEW: agar parent ne apni location bheji hai, to sirf un babysitters ko dikhao
        //            // jinki set ki hui radius parent ki location ko cover karti hai
        //            if (parentLat.HasValue && parentLng.HasValue)
        //            {
        //                var withDistance = sitters
        //                    .Where(s => s.latitude.HasValue && s.longitude.HasValue && s.radius_km.HasValue)
        //                    .Select(s => new
        //                    {
        //                        s.babysitter_id,
        //                        s.full_name,
        //                        s.charges,
        //                        s.experience,
        //                        s.picture,
        //                        s.city,
        //                        s.phone_no,
        //                        s.gender,
        //                        s.age,
        //                        s.AvgRating,
        //                        distance_km = CalculateDistanceKm(parentLat.Value, parentLng.Value, s.latitude.Value, s.longitude.Value),
        //                        radius_km = s.radius_km.Value
        //                    })
        //                    .Where(s => s.distance_km <= s.radius_km)
        //                    .OrderBy(s => s.distance_km)
        //                    .ToList();

        //                return Ok(withDistance);
        //            }

        //            // 🔹 purana fallback (location na bheji ho tab)
        //            if (sitters.Count == 0 && rating == 0)
        //            {
        //                var fallbackSitters = db.Babysitters
        //                    .Where(b => b.city.ToLower() == city.ToLower())
        //                    .Select(b => new
        //                    {
        //                        b.babysitter_id,
        //                        b.full_name,
        //                        b.charges,
        //                        b.experience,
        //                        b.picture,
        //                        b.city,
        //                        b.phone_no,
        //                        b.gender,
        //                        b.age,
        //                        AvgRating = db.Ratings
        //                            .Where(r => r.babysitter_id == b.babysitter_id)
        //                            .Average(r => (decimal?)r.rating1) ?? 0,
        //                        Message = "Schedule not found, showing all babysitters"
        //                    })
        //                    .ToList();

        //                return Ok(fallbackSitters);
        //            }

        //            return Ok(sitters);
        //        }
        //        catch (Exception ex)
        //        {
        //            return InternalServerError(ex);
        //        }
        //    }

        //    // 🔥 NEW: Haversine formula — do GPS points ke beech ka distance km mein
        //    private double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
        //    {
        //        var R = 6371.0; // Earth radius in km
        //        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        //        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        //        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
        //                Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
        //                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        //        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        //        return R * c;
        //    }


















        // hey
        //Is mein ye naya hai:
        //Nayi babysitter ki rating 5.0, is_new, review_count.
        //is_favourite, aur tarteeb: favourite pehle, phir zyada rating, phir zyada reviews (location search mein aakhir mein faasla).
        // Us din aur waqt par jis ki pehle se Accepted ya InProgress job ho, wo search mein nahi aati (takrao ki jaanch).
        


        [HttpGet]
        [Route("SearchBabysitters")]
        public IHttpActionResult SearchBabysitters(
    string city,
    string availabilityType,
    DateTime startDate,
    DateTime endDate,
    string days,
    TimeSpan startTime,
    TimeSpan endTime,
    int rating = 0,
    double? parentLat = null,
    double? parentLng = null,
    int? parentId = null)
        {
            try
            {
                JobHelper.CloseExpiredJobs(db);

                var selectedDays = string.IsNullOrEmpty(days)
                    ? new List<string>()
                    : days.Split(',').ToList();

                string targetDayFull = startDate.DayOfWeek.ToString();
                string targetDayShort = startDate.ToString("ddd");

                DateTime dayOnly = startDate.Date; // jis time wo off ho kisi parent ko babysitter show na ho uski availability,  jo break par hai wo kisi ko nahi dikhti

                int me = parentId ?? 0;
                var familyIds = CryHelper.FamilyOwnerIds(db, me);
                var blockedIds = db.BlockedBabysitters.Where(x => x.parent_id == me).Select(x => x.babysitter_id).ToList();
                var favIds = db.FavouriteBabysitters.Where(f => f.parent_id == me).Select(f => f.babysitter_id).ToList();

                IQueryable<Babysitter> query = db.Babysitters.AsQueryable();

                if (!string.IsNullOrEmpty(city))
                    query = query.Where(b => b.city.ToLower() == city.ToLower());

                // jis ki job chal rahi hai wo doosre parents ko nahi (family ko dikhti hai)
                query = query.Where(b => !db.Hires.Any(h =>
                    h.babysitter_id == b.babysitter_id &&
                    h.status == "InProgress" &&
                    (h.parent_id == null || !familyIds.Contains(h.parent_id.Value))));

                // block ki hui babysitters nahi hire kar saky
                query = query.Where(b => !blockedIds.Contains(b.babysitter_id));

                // jo break par hai wo kisi ko nahi dikhti
                query = query.Where(b => !b.on_break);

                // badli ke profile search mein nahi aate, koi unhein seedha hire nahi kar sakta
                query = query.Where(b => b.main_babysitter_id == null);

                if (availabilityType == "oneDay")
                {
                    query = query.Where(b => b.Schedules.Any(s =>
                        (s.day == targetDayFull || s.day == targetDayShort) &&
                        s.start_time <= startTime &&
                        s.end_time >= endTime));

                    // us din us waqt pehle se accept ya chalti job ho to babysitter free nahi
                    DateTime day = startDate.Date;
                    query = query.Where(b => !db.Hires.Any(h =>
                        h.babysitter_id == b.babysitter_id &&
                        (h.status == "Accepted" || h.status == "InProgress") &&
                        h.date == day &&
                        h.start_time < endTime &&
                        h.end_time > startTime));
                }
                else if (availabilityType == "repeat")
                {
                    if (selectedDays.Any())
                    {
                        query = query.Where(b => b.Schedules.Any(s =>
                            selectedDays.Contains(s.day) &&
                            s.start_time <= startTime &&
                            s.end_time >= endTime));
                    }
                }

                var raw = query
                    .Select(b => new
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
                        b.latitude,
                        b.longitude,
                        b.radius_km,
                        avg = db.Ratings.Where(r => r.babysitter_id == b.babysitter_id).Average(r => (decimal?)r.rating1),
                        review_count = db.Ratings.Count(r => r.babysitter_id == b.babysitter_id)
                    })
                    .ToList();



                // off din: usi din (ya repeat search ke chune hue dinon mein) jin ki chhutti ho
                var rawIds = raw.Select(x => x.babysitter_id).ToList();
                DateTime rangeStart = startDate.Date;
                DateTime rangeEnd = (availabilityType == "repeat" ? endDate : startDate).Date;
                var offRows = db.OffDays
                    .Where(o => rawIds.Contains(o.babysitter_id) && o.off_date >= rangeStart && o.off_date <= rangeEnd)
                    .Select(o => new { o.babysitter_id, o.off_date })
                    .ToList();

                var offIds = new HashSet<int>();
                foreach (var o in offRows)
                {
                    bool hits = true;
                    if (availabilityType == "repeat" && selectedDays.Any())
                    {
                        string full = o.off_date.DayOfWeek.ToString();
                        hits = selectedDays.Contains(full) || selectedDays.Contains(full.Substring(0, 3));
                    }
                    if (hits) offIds.Add(o.babysitter_id);
                }
                raw = raw.Where(x => !offIds.Contains(x.babysitter_id)).ToList();

                // review nahi = nayi babysitter = 5.0
                var sitters = raw.Select(s => new
                {
                    s.babysitter_id,
                    s.full_name,
                    s.charges,
                    s.experience,
                    s.picture,
                    s.city,
                    s.phone_no,
                    s.gender,
                    s.age,
                    s.latitude,
                    s.longitude,
                    s.radius_km,
                    AvgRating = s.review_count == 0 ? 5.0 : Math.Round((double)(s.avg ?? 0), 1),
                    s.review_count,
                    is_new = s.review_count == 0,
                    is_favourite = favIds.Contains(s.babysitter_id)
                }).ToList();

                if (rating > 0)
                    sitters = sitters.Where(s => s.AvgRating >= rating).ToList();

                if (parentLat.HasValue && parentLng.HasValue)
                {
                    var withDistance = sitters
                        .Where(s => s.latitude.HasValue && s.longitude.HasValue && s.radius_km.HasValue)
                        .Select(s => new
                        {
                            s.babysitter_id,
                            s.full_name,
                            s.charges,
                            s.experience,
                            s.picture,
                            s.city,
                            s.phone_no,
                            s.gender,
                            s.age,
                            s.AvgRating,
                            s.review_count,
                            s.is_new,
                            s.is_favourite,
                            distance_km = CalculateDistanceKm(parentLat.Value, parentLng.Value, s.latitude.Value, s.longitude.Value),
                            radius_km = s.radius_km.Value
                        })
                        .Where(s => s.distance_km <= s.radius_km)
                        .OrderByDescending(s => s.is_favourite)
                        .ThenByDescending(s => s.AvgRating)
                        .ThenByDescending(s => s.review_count)
                        .ThenBy(s => s.distance_km)
                        .ToList();

                    return Ok(withDistance);
                }

                // schedule nahi mila: city ki saari (busy aur blocked ke baghair)
                if (sitters.Count == 0 && rating == 0 && !string.IsNullOrEmpty(city))
                {
                    var fbRaw = db.Babysitters
                        .Where(b => b.city.ToLower() == city.ToLower())
                        .Where(b => !db.Hires.Any(h =>
                            h.babysitter_id == b.babysitter_id &&
                            h.status == "InProgress" &&
                            (h.parent_id == null || !familyIds.Contains(h.parent_id.Value))))
                        .Where(b => !blockedIds.Contains(b.babysitter_id))

                        .Where(b => !b.on_break) // jo break pe ho wo kisi parent ko show na ho 

                        .Where(b => b.main_babysitter_id == null) // badli ke profile search mein nahi aate, koi unhein seedha hire nahi kar sakta

.Where(b => !db.OffDays.Any(o => o.babysitter_id == b.babysitter_id && o.off_date == dayOnly))

                        .Select(b => new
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
                            avg = db.Ratings.Where(r => r.babysitter_id == b.babysitter_id).Average(r => (decimal?)r.rating1),
                            review_count = db.Ratings.Count(r => r.babysitter_id == b.babysitter_id)
                        })
                        .ToList();

                    var fallbackSitters = fbRaw.Select(b => new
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
                        AvgRating = b.review_count == 0 ? 5.0 : Math.Round((double)(b.avg ?? 0), 1),
                        b.review_count,
                        is_new = b.review_count == 0,
                        is_favourite = favIds.Contains(b.babysitter_id),
                        Message = "Schedule not found, showing all babysitters"
                    })
                    .OrderByDescending(s => s.is_favourite)
                    .ThenByDescending(s => s.AvgRating)
                    .ToList();

                   

                    return Ok(fallbackSitters);
                }

                return Ok(sitters
                    .OrderByDescending(s => s.is_favourite)
                    .ThenByDescending(s => s.AvgRating)
                    .ThenByDescending(s => s.review_count)
                    .ToList());
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        // 🔥 Haversine formula — do GPS points ke beech ka distance km mein
        private double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
        {
            var R = 6371.0; // Earth radius in km
            var dLat = (lat2 - lat1) * Math.PI / 180.0;
            var dLon = (lon2 - lon1) * Math.PI / 180.0;
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }


        //http://192.168.100.16:5001/api/Auth/SearchBabysitters?city=&availabilityType=oneDay&startDate=2026-09-23&endDate=2026-09-23&days=&startTime=16:00:00&endTime=18:00:00&rating=0&parentLat=33.6844&parentLng=73.0479



        // check data for post man
        //        // {
        //  "babysitter_id": 1,
        //  "city": "Rawalpindi",
        //  "slots": [
        //    {
        //      "day": "Monday",
        //      "start_time": "09:00:00",
        //      "end_time": "17:00:00"
        //    }
        //  ]
        //}















        //[HttpPost]
        //        [Route("SetAvailability")]
        //        public IHttpActionResult SetAvailability(SetAvailabiltyModel model)
        //        {
        //            try
        //            {


        //                // 🔥 LOG 1: Model data check
        //                System.Diagnostics.Debug.WriteLine($"Babysitter ID: {model.babysitter_id}");
        //                System.Diagnostics.Debug.WriteLine($"City: {model.city}");
        //                System.Diagnostics.Debug.WriteLine($"Slots Count: {model.slots.Count}");

        //                // 🔥 1. Pehle babysitter ki city update karo
        //                var babysitter = db.Babysitters.Find(model.babysitter_id);
        //                if (babysitter != null && !string.IsNullOrEmpty(model.city))
        //                {
        //                    babysitter.city = model.city;
        //                    System.Diagnostics.Debug.WriteLine("City updated in babysitter table");
        //                }

        //                // 🔥 2. Purani availability delete karo
        //                var existingSchedules = db.Schedules
        //                    .Where(s => s.babysitter_id == model.babysitter_id)
        //                    .ToList();

        //                System.Diagnostics.Debug.WriteLine($"Existing schedules to delete: {existingSchedules.Count}");

        //                foreach (var schedule in existingSchedules)
        //                {
        //                    db.Schedules.Remove(schedule);
        //                }

        //                // 🔥 3. Nai availability insert karo
        //                int insertedCount = 0;

        //                foreach (var slot in model.slots)
        //                {
        //                    System.Diagnostics.Debug.WriteLine($"Processing slot: Day={slot.day}, Start={slot.start_time}, End={slot.end_time}");

        //                    // Parse TimeSpan
        //                    TimeSpan start = TimeSpan.Parse(slot.start_time);
        //                    TimeSpan end = TimeSpan.Parse(slot.end_time);

        //                    // Check duplicate
        //                    bool exists = db.Schedules.Any(s =>
        //                        s.babysitter_id == model.babysitter_id &&
        //                        s.day == slot.day &&
        //                        s.start_time == start &&
        //                        s.end_time == end);

        //                    System.Diagnostics.Debug.WriteLine($"Slot exists: {exists}");

        //                    if (!exists)
        //                    {
        //                        var schedule = new Schedule
        //                        {
        //                            babysitter_id = model.babysitter_id,
        //                            day = slot.day,
        //                            start_time = start,
        //                            end_time = end
        //                        };
        //                        db.Schedules.Add(schedule);
        //                        insertedCount++;
        //                        System.Diagnostics.Debug.WriteLine($"Slot added: {slot.day}");
        //                    }
        //                }

        //                System.Diagnostics.Debug.WriteLine($"Total inserted: {insertedCount}");

        //                int saveResult = db.SaveChanges();
        //                System.Diagnostics.Debug.WriteLine($"SaveChanges result: {saveResult} rows affected");

        //                return Ok(new
        //                {
        //                    message = "Availability Saved Successfully",
        //                    city = model.city,
        //                    insertedCount = insertedCount,
        //                    saveResult = saveResult
        //                });
        //            }
        //            catch (Exception ex)
        //            {
        //                System.Diagnostics.Debug.WriteLine($"ERROR: {ex.Message}");
        //                if (ex.InnerException != null)
        //                    System.Diagnostics.Debug.WriteLine($"Inner: {ex.InnerException.Message}");

        //                return BadRequest(ex.Message);


        // check data for postman
        //                {
        //                    "babysitter_id": 1,
        //  "city": "Rawalpindi",
        //  "slots": [
        //    {
        //                        "day": "Monday",
        //      "start_time": "09:00:00",
        //      "end_time": "17:00:00"
        //    }
        //  ]
        //}
        //    }
        // }














        // ye WAALI SAI CHAL RAHI THI  MAP Use karny se pehle ye usse kar rha tha.

        //    [HttpPost]
        //    [Route("SetAvailability")]
        //    public IHttpActionResult SetAvailability(SetAvailabiltyModel model)
        //    {
        //        try
        //        {
        //            // 🔥 ========== VALIDATIONS (TOP PE) ==========

        //            // 1. Check if model is null
        //            if (model == null)
        //            {
        //                return BadRequest("Model is null. Please send valid data.");
        //            }

        //            // 2. Check if babysitter_id is valid
        //            if (model.babysitter_id <= 0)
        //            {
        //                return BadRequest("Invalid babysitter ID. Please login again.");
        //            }

        //            // 3. Check if city is provided
        //            if (string.IsNullOrEmpty(model.city))
        //            {
        //                return BadRequest("City is required. Please enter your city.");
        //            }

        //            // 4. Check if slots are provided
        //            if (model.slots == null || model.slots.Count == 0)
        //            {
        //                return BadRequest("Slots are missing. Please select at least one time slot.");
        //            }

        //            // 🔥 ========== LOGGING ==========
        //            System.Diagnostics.Debug.WriteLine($"===== SET AVAILABILITY START =====");
        //            System.Diagnostics.Debug.WriteLine($"Babysitter ID: {model.babysitter_id}");
        //            System.Diagnostics.Debug.WriteLine($"City: {model.city}");
        //            System.Diagnostics.Debug.WriteLine($"Slots Count: {model.slots.Count}");

        //            // 🔥 ========== 1. UPDATE BABYSITTER CITY ==========
        //            var babysitter = db.Babysitters.Find(model.babysitter_id);
        //            if (babysitter == null)
        //            {
        //                return BadRequest($"Babysitter with ID {model.babysitter_id} not found.");
        //            }

        //            if (!string.IsNullOrEmpty(model.city))
        //            {
        //                babysitter.city = model.city;
        //                System.Diagnostics.Debug.WriteLine("✅ City updated in babysitter table");
        //            }

        //            // 🔥 ========== 2. DELETE OLD AVAILABILITY ==========
        //            var existingSchedules = db.Schedules
        //                .Where(s => s.babysitter_id == model.babysitter_id)
        //                .ToList();

        //            System.Diagnostics.Debug.WriteLine($"Existing schedules to delete: {existingSchedules.Count}");

        //            foreach (var schedule in existingSchedules)
        //            {
        //                db.Schedules.Remove(schedule);
        //            }
        //            System.Diagnostics.Debug.WriteLine("✅ Old schedules deleted");

        //            // 🔥 ========== 3. INSERT NEW AVAILABILITY ==========
        //            int insertedCount = 0;
        //            List<string> errors = new List<string>();

        //            foreach (var slot in model.slots)
        //            {
        //                try
        //                {
        //                    // Validate slot
        //                    if (string.IsNullOrEmpty(slot.day))
        //                    {
        //                        errors.Add($"Slot has no day: {slot.start_time}-{slot.end_time}");
        //                        continue;
        //                    }

        //                    if (string.IsNullOrEmpty(slot.start_time) || string.IsNullOrEmpty(slot.end_time))
        //                    {
        //                        errors.Add($"Slot {slot.day} has invalid time: start={slot.start_time}, end={slot.end_time}");
        //                        continue;
        //                    }

        //                    System.Diagnostics.Debug.WriteLine($"Processing slot: Day={slot.day}, Start={slot.start_time}, End={slot.end_time}");

        //                    // Parse TimeSpan
        //                    TimeSpan start = TimeSpan.Parse(slot.start_time);
        //                    TimeSpan end = TimeSpan.Parse(slot.end_time);

        //                    // Check duplicate (though we already deleted old, still check)
        //                    bool exists = db.Schedules.Any(s =>
        //                        s.babysitter_id == model.babysitter_id &&
        //                        s.day == slot.day &&
        //                        s.start_time == start &&
        //                        s.end_time == end);

        //                    if (!exists)
        //                    {
        //                        var schedule = new Schedule
        //                        {
        //                            babysitter_id = model.babysitter_id,
        //                            day = slot.day,
        //                            start_time = start,
        //                            end_time = end
        //                        };
        //                        db.Schedules.Add(schedule);
        //                        insertedCount++;
        //                        System.Diagnostics.Debug.WriteLine($"✅ Slot added: {slot.day} {slot.start_time}-{slot.end_time}");
        //                    }
        //                    else
        //                    {
        //                        System.Diagnostics.Debug.WriteLine($"⚠️ Slot already exists (skipped): {slot.day}");
        //                    }
        //                }
        //                catch (Exception slotEx)
        //                {
        //                    errors.Add($"Error processing slot {slot.day}: {slotEx.Message}");
        //                    System.Diagnostics.Debug.WriteLine($"❌ Slot error: {slotEx.Message}");
        //                }
        //            }

        //            System.Diagnostics.Debug.WriteLine($"Total inserted: {insertedCount}");

        //            // 🔥 ========== 4. SAVE CHANGES ==========
        //            int saveResult = db.SaveChanges();
        //            System.Diagnostics.Debug.WriteLine($"SaveChanges result: {saveResult} rows affected");

        //            // 🔥 ========== 5. RETURN RESPONSE ==========
        //            if (errors.Count > 0)
        //            {
        //                return Ok(new
        //                {
        //                    message = "Availability saved with some warnings",
        //                    city = model.city,
        //                    insertedCount = insertedCount,
        //                    saveResult = saveResult,
        //                    warnings = errors
        //                });
        //            }

        //            return Ok(new
        //            {
        //                message = "Availability Saved Successfully ✅",
        //                city = model.city,
        //                insertedCount = insertedCount,
        //                saveResult = saveResult
        //            });
        //        }
        //        catch (Exception ex)
        //        {
        //            System.Diagnostics.Debug.WriteLine($"❌ ERROR: {ex.Message}");
        //            if (ex.InnerException != null)
        //                System.Diagnostics.Debug.WriteLine($"❌ Inner: {ex.InnerException.Message}");

        //            return BadRequest($"Error: {ex.Message}");
        //        }
        //    }
        //}



        //}


        [HttpPost]
        [Route("SetAvailability")]
        public IHttpActionResult SetAvailability(SetAvailabiltyModel model)
        {
            try
            {
                // 🔥 ========== VALIDATIONS (TOP PE) ==========
                if (model == null)



                {
                    return BadRequest("Model is null. Please send valid data.");
                }

                if (model.babysitter_id <= 0)
                {
                    return BadRequest("Invalid babysitter ID. Please login again.");
                }

                if (string.IsNullOrEmpty(model.city))
                {
                    return BadRequest("City is required. Please enter your city.");
                }

                if (model.slots == null || model.slots.Count == 0)
                {
                    return BadRequest("Slots are missing. Please select at least one time slot.");
                }

                // 🔥 ========== LOGGING ==========
                System.Diagnostics.Debug.WriteLine($"===== SET AVAILABILITY START =====");
                System.Diagnostics.Debug.WriteLine($"Babysitter ID: {model.babysitter_id}");
                System.Diagnostics.Debug.WriteLine($"City: {model.city}");
                System.Diagnostics.Debug.WriteLine($"Latitude: {model.latitude}, Longitude: {model.longitude}, Radius: {model.radius_km}");
                System.Diagnostics.Debug.WriteLine($"Slots Count: {model.slots.Count}");

                // 🔥 ========== 1. UPDATE BABYSITTER CITY + LOCATION ==========
                var babysitter = db.Babysitters.Find(model.babysitter_id);
                if (babysitter == null)
                {
                    return BadRequest($"Babysitter with ID {model.babysitter_id} not found.");
                }

                if (!string.IsNullOrEmpty(model.city))
                {
                    babysitter.city = model.city;
                    System.Diagnostics.Debug.WriteLine("✅ City updated in babysitter table");
                }

                // 🔥 NEW: save location + radius
                babysitter.latitude = model.latitude;
                babysitter.longitude = model.longitude;
                babysitter.radius_km = model.radius_km;
                System.Diagnostics.Debug.WriteLine("✅ Location + radius updated in babysitter table");

                // 🔥 ========== 2. DELETE OLD AVAILABILITY ==========
                var existingSchedules = db.Schedules
                    .Where(s => s.babysitter_id == model.babysitter_id)
                    .ToList();

                System.Diagnostics.Debug.WriteLine($"Existing schedules to delete: {existingSchedules.Count}");

                foreach (var schedule in existingSchedules)
                {
                    db.Schedules.Remove(schedule);
                }
                System.Diagnostics.Debug.WriteLine("✅ Old schedules deleted");

                // 🔥 ========== 3. INSERT NEW AVAILABILITY ==========
                int insertedCount = 0;
                List<string> errors = new List<string>();

                foreach (var slot in model.slots)
                {
                    try
                    {
                        if (string.IsNullOrEmpty(slot.day))
                        {
                            errors.Add($"Slot has no day: {slot.start_time}-{slot.end_time}");
                            continue;
                        }

                        if (string.IsNullOrEmpty(slot.start_time) || string.IsNullOrEmpty(slot.end_time))
                        {
                            errors.Add($"Slot {slot.day} has invalid time: start={slot.start_time}, end={slot.end_time}");
                            continue;
                        }

                        System.Diagnostics.Debug.WriteLine($"Processing slot: Day={slot.day}, Start={slot.start_time}, End={slot.end_time}");

                        TimeSpan start = TimeSpan.Parse(slot.start_time);
                        TimeSpan end = TimeSpan.Parse(slot.end_time);

                        bool exists = db.Schedules.Any(s =>
                            s.babysitter_id == model.babysitter_id &&
                            s.day == slot.day &&
                            s.start_time == start &&
                            s.end_time == end);

                        if (!exists)
                        {
                            var schedule = new Schedule

                            {
                                babysitter_id = model.babysitter_id,
                                day = slot.day,
                                start_time = start,
                                end_time = end
                            };
                            db.Schedules.Add(schedule);
                            insertedCount++;
                            System.Diagnostics.Debug.WriteLine($"✅ Slot added: {slot.day} {slot.start_time}-{slot.end_time}");
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"⚠️ Slot already exists (skipped): {slot.day}");
                        }
                    }
                    catch (Exception slotEx)
                    {
                        errors.Add($"Error processing slot {slot.day}: {slotEx.Message}");
                        System.Diagnostics.Debug.WriteLine($"❌ Slot error: {slotEx.Message}");
                    }
                }

                System.Diagnostics.Debug.WriteLine($"Total inserted: {insertedCount}");

                // 🔥 ========== 4. SAVE CHANGES ==========
                int saveResult = db.SaveChanges();
                System.Diagnostics.Debug.WriteLine($"SaveChanges result: {saveResult} rows affected");

                // 🔥 ========== 5. RETURN RESPONSE ==========
                if (errors.Count > 0)
                {
                    return Ok(new
                    {
                        message = "Availability saved with some warnings",
                        city = model.city,
                        latitude = model.latitude,
                        longitude = model.longitude,
                        radius_km = model.radius_km,
                        insertedCount = insertedCount,
                        saveResult = saveResult,
                        warnings = errors
                    });
                }

                return Ok(new
                {
                    message = "Availability Saved Successfully ✅",
                    city = model.city,
                    latitude = model.latitude,
                    longitude = model.longitude,
                    radius_km = model.radius_km,
                    insertedCount = insertedCount,
                    saveResult = saveResult
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ ERROR: {ex.Message}");
                if (ex.InnerException != null)
                    System.Diagnostics.Debug.WriteLine($"❌ Inner: {ex.InnerException.Message}");

                return BadRequest($"Error: {ex.Message}");
            }
        }









        // Babysitter ki saved availability wapas lao (screen khulte hi) agar babysitter back jaa k wapis aye tou usy nazar aa rahi ho jo us ne pehle apni availability set ki thi
        // GET /api/Auth/GetAvailability?babysitterId=3
        [HttpGet]
        [Route("GetAvailability")]
        public IHttpActionResult GetAvailability(int babysitterId)
        {
            try
            {
                var babysitter = db.Babysitters.Find(babysitterId);
                if (babysitter == null)
                    return NotFound();

                var slots = db.Schedules
                    .Where(s => s.babysitter_id == babysitterId)
                    .ToList()
                    .Select(s => new
                    {
                        day = s.day,
                        start_time = s.start_time.ToString(),   // "08:00:00"
                        end_time = s.end_time.ToString()
                    })
                    .ToList();

                return Ok(new
                {
                    city = babysitter.city,
                    latitude = babysitter.latitude,
                    longitude = babysitter.longitude,
                    radius_km = babysitter.radius_km,
                    slots = slots
                });
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        // Reset: saare schedule slots database se delete
        // POST /api/Auth/ClearAvailability?babysitterId=3
        [HttpPost]
        [Route("ClearAvailability")]
        public IHttpActionResult ClearAvailability(int babysitterId)
        {
            try
            {
                var schedules = db.Schedules.Where(s => s.babysitter_id == babysitterId).ToList();

                foreach (var s in schedules)
                    db.Schedules.Remove(s);

                db.SaveChanges();

                return Ok(new { message = "Availability cleared", removed = schedules.Count });
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }








        // Babysitter ko apni profile sai nazar aaye



        [HttpGet]
        [Route("GetBabysitterProfile")]
        public HttpResponseMessage GetBabysitterProfile(int babysitterId)
        {
            try
            {
                var sitter = db.Babysitters
                    .Where(b => b.babysitter_id == babysitterId)
                    .Select(b => new
                    {
                        b.babysitter_id,
                        b.full_name,
                        b.email,
                        b.phone_no,
                        b.cnic,
                        b.gender,
                        b.age,
                        b.city,
                        b.address,
                        b.experience,
                        b.min_child_age,
                        b.max_child_age,
                        b.charges,
                        b.picture,
                        AvgRating = db.Ratings
                            .Where(r => r.babysitter_id == b.babysitter_id)
                            .Average(r => (decimal?)r.rating1) ?? 0,
                        RatingCount = db.Ratings.Count(r => r.babysitter_id == b.babysitter_id)
                    })
                    .FirstOrDefault();

                if (sitter == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Babysitter not found");

                return Request.CreateResponse(HttpStatusCode.OK, sitter);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }


    }
}











//using System;
//using System.Linq;
//using System.Net;
//using System.Net.Http;
//using System.Web.Http;
//using Final_year_1_project_Api;

//namespace Final_year_1_project_Api.Controllers
//{
//    public class AuthController : ApiController
//    {
//        BabySitterBookingAndBabyMinderEntities db = new BabySitterBookingAndBabyMinderEntities();

// 1. Purana Function (Strings parameters ke sath - Adjusted for DB names)
//[HttpPost]
//public HttpResponseMessage CreateParentAccount(string full_name, string email, string password, string cnic, string phone_no, string address)
//{
//    try
//    {
//        Parent parentsReg = new Parent
//        {
//            full_name = full_name,
//            email = email,
//            password = password,
//            cnic = cnic,
//            phone_no = phone_no,
//            address = address,
//            picture = "" // Empty string for default
//        };

//        db.Parents.Add(parentsReg);
//        db.SaveChanges();

//        return Request.CreateResponse(HttpStatusCode.OK, "Success");
//    }
//    catch (Exception ex)
//    {
//        var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
//        return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
//    }


// 2. Naya Function (Direct Model receive karne ke liye - RECOMMENDED for Flutter)
//        [HttpPost]
//        public HttpResponseMessage CreateParent(Parent parent)
//        {
//            try
//            {
//                if (parent == null)
//                {
//                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");
//                }

//                // Database mein add karein
//                db.Parents.Add(parent);
//                db.SaveChanges();

//                return Request.CreateResponse(HttpStatusCode.OK, true);
//            }
//            catch (Exception ex)
//            {
//                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
//                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
//            }
//        }

//        [HttpGet]
//        public HttpResponseMessage Login(String email, String password)
//        {
//            try
//            {
//                var parent = db.Parents.Where(pa => pa.email == email && pa.password == password).
//                     Select(p => new
//                     {
//                         p.parent_id,
//                         p.full_name,
//                         p.email,
//                         p.password,
//                         p.cnic,
//                         p.phone_no,
//                         p.address

//                     }).FirstOrDefault();
//                if (parent == null)
//                    return Request.CreateResponse(HttpStatusCode.NoContent);

//                //    db.SaveChanges();
//                return Request.CreateResponse(HttpStatusCode.OK, parent);

//            }
//            catch (Exception ex)
//            {
//                return Request.CreateResponse(HttpStatusCode.InternalServerError, ex.Message);
//            }
//        }
//    }
//}