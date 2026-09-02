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

        [HttpPost]
        public HttpResponseMessage CreateBabySitter(Babysitter babysitter)
        {
            try
            {
                if (babysitter == null)
                {
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is null");
                }

                db.Babysitters.Add(babysitter);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, true);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Request.CreateResponse(HttpStatusCode.InternalServerError, msg);
            }
        }//createBabySitter fnt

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
        //            var sitters = db.Babysitters
        //                .Where(b => b.city.ToLower() == city.ToLower())

        //                // 🔥 REAL MATCHING LOGIC
        //                .Where(b => b.Schedules.Any(s =>
        //                    s.date >= startDate &&
        //                    s.date <= endDate &&
        //                    s.time >= startTime &&
        //                    s.time <= endTime
        //                ))

        //                .Select(b => new
        //                { b.city, b.availabilityT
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

        //            // Rating filter
        //            if (rating > 0)
        //            {
        //                sitters = sitters.Where(s => s.Rating >= rating).ToList();
        //            }

        //            return Ok(sitters);
        //        }
        //    }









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
        //int rating = 0
        //        )
        //    {
        //        var selectedDays = string.IsNullOrEmpty(days)
        //            ? new List<string>()
        //            : days.Split(',').ToList();

        //        var sitters = db.Babysitters
        //            .Where(b => b.city.ToLower() == city.ToLower())

        //            // 🔥 REAL MATCHING WITH DAY + TIME
        //            .Where(b => b.Schedules.Any(s =>
        //                (selectedDays.Count == 0 || selectedDays.Contains(s.day)) &&
        //                s.start_time <= startTime &&
        //                s.end_time >= endTime
        //            ))

        //            .Select(b => new
        //            {
        //                b.babysitter_id,
        //                b.full_name,
        //                b.charges,
        //                b.experience,
        //                b.picture,

        //                Rating = db.Ratings
        //                    .Where(r => r.babysitter_id == b.babysitter_id)
        //                    .Average(r => (decimal?)r.rating1) ?? 0
        //            })
        //            .ToList();

        //        // ⭐ Rating filter
        //        if (rating > 0)
        //        {
        //            sitters = sitters.Where(s => s.Rating >= rating).ToList();
        //        }

        //        return Ok(sitters);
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
    int rating = 0)
        {
            try
            {
                var selectedDays = string.IsNullOrEmpty(days)
                    ? new List<string>()
                    : days.Split(',').ToList();

                // 🔥 Day of week from startDate
                string targetDayFull = startDate.DayOfWeek.ToString(); // "Monday"
                string targetDayShort = startDate.ToString("ddd"); // "Mon"

                // 🔥 Base query: filter by city
                var query = db.Babysitters.Where(b => b.city.ToLower() == city.ToLower());

                // 🔥 Apply schedule matching
                if (availabilityType == "oneDay")
                {
                    // Sirf ek specific day check karo
                    query = query.Where(b => b.Schedules.Any(s =>
                        (s.day == targetDayFull || s.day == targetDayShort) &&  // Dono formats check karo
                        s.start_time <= startTime &&
                        s.end_time >= endTime
                    ));
                }
                else if (availabilityType == "repeat")
                {
                    if (selectedDays.Any())
                    {
                        query = query.Where(b => b.Schedules.Any(s =>
                            selectedDays.Contains(s.day) &&
                            s.start_time <= startTime &&
                            s.end_time >= endTime
                        ));
                    }
                }

                // 🔹 Get results with rating
                var sitters = query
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
                        AvgRating = db.Ratings
                            .Where(r => r.babysitter_id == b.babysitter_id)
                            .Average(r => (decimal?)r.rating1) ?? 0
                    })
                    .ToList();

                // 🔹 Apply rating filter
                if (rating > 0)
                {
                    sitters = sitters.Where(s => s.AvgRating >= rating).ToList();
                }

                // 🔥 Agar ab bhi result nahi aata to saare babysitters without schedule match dikhao
                if (sitters.Count == 0 && rating == 0)
                {
                    // Fallback: Sirf city ke basis pe babysitters dikhao
                    var fallbackSitters = db.Babysitters
                        .Where(b => b.city.ToLower() == city.ToLower())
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
                            AvgRating = db.Ratings
                                .Where(r => r.babysitter_id == b.babysitter_id)
                                .Average(r => (decimal?)r.rating1) ?? 0,
                            Message = "Schedule not found, showing all babysitters"
                        })
                        .ToList();

                    return Ok(fallbackSitters);
                }

                return Ok(sitters);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }
        //http://192.168.100.16:5001/api/Auth/SearchBabysitters?city=Rawalpindi&availabilityType=oneDay&startDate=2026-05-10&endDate=2026-05-10&days=&startTime=09:00:00&endTime=17:00:00&rating=0
        //http://192.168.100.16:5001/api/Auth/SearchBabysitters?city=Karachi&availabilityType=oneDay&startDate=2026-05-4&endDate=2026-05-4&days=&startTime=08:00:00.0000000&endTime=10:00:00.0000000&rating=0

        //[HttpPost]
        //[Route("SetAvailability")]
        //public IHttpActionResult SetAvailability(SetAvailabiltyModel model)
        //{
        //    try
        //    {
        //        foreach (var slot in model.slots)
        //        {
        //            var schedule = new Schedule
        //            {
        //                babysitter_id = model.babysitter_id,
        //                day = slot.day,
        //                start_time = TimeSpan.Parse(slot.start_time),
        //                end_time = TimeSpan.Parse(slot.end_time)
        //            };

        //            db.Schedules.Add(schedule);
        //        }

        //        db.SaveChanges();

        //        return Ok("Saved Successfully");
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(ex.Message);
        //    }
        //}



        //[HttpPost]
        //[Route("SetAvailability")]
        //public IHttpActionResult SetAvailability(SetAvailabiltyModel model)
        //{
        //    try
        //    {
        //        // 🔥 1. Pehle babysitter ki city update karo
        //        var babysitter = db.Babysitters.Find(model.babysitter_id);
        //        if (babysitter != null && !string.IsNullOrEmpty(model.city))
        //        {
        //            babysitter.city = model.city;
        //        }

        //        // 🔥 2. Purani availability delete karo (optional - agar replace karna hai to)
        //        var existingSchedules = db.Schedules
        //            .Where(s => s.babysitter_id == model.babysitter_id)
        //            .ToList();

        //        db.Schedules.RemoveRange(existingSchedules);

        //        // 🔥 3. Nai availability insert karo
        //        foreach (var slot in model.slots)
        //        {
        //            // 🔥 Check duplicate (agar remove nahi karna to)
        //            bool exists = db.Schedules.Any(s =>
        //                s.babysitter_id == model.babysitter_id &&
        //                s.day == slot.day &&
        //                s.start_time == TimeSpan.Parse(slot.start_time) &&
        //                s.end_time == TimeSpan.Parse(slot.end_time));

        //            if (!exists)
        //            {
        //                var schedule = new Schedule
        //                {
        //                    babysitter_id = model.babysitter_id,
        //                    day = slot.day,
        //                    start_time = TimeSpan.Parse(slot.start_time),
        //                    end_time = TimeSpan.Parse(slot.end_time)
        //                };
        //                db.Schedules.Add(schedule);
        //            }
        //        }

        //        db.SaveChanges();
        //        return Ok(new { message = "Availability Saved Successfully", city = model.city });
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(ex.Message);
        //    }
        //}









        //[HttpPost]
        //[Route("SetAvailability")]
        //public IHttpActionResult SetAvailability(SetAvailabiltyModel model)
        //{
        //    try
        //    {
        //        // 🔥 1. Pehle babysitter ki city update karo
        //        var babysitter = db.Babysitters.Find(model.babysitter_id);
        //        if (babysitter != null && !string.IsNullOrEmpty(model.city))
        //        {
        //            babysitter.city = model.city;
        //        }

        //        // 🔥 2. Purani availability delete karo (Entity Framework .NET Framework style)
        //        var existingSchedules = db.Schedules
        //            .Where(s => s.babysitter_id == model.babysitter_id)
        //            .ToList();

        //        // 🔥 FOR .NET FRAMEWORK: Loop se delete karo
        //        foreach (var schedule in existingSchedules)
        //        {
        //            db.Schedules.Remove(schedule);  // RemoveRange ki jagah Remove use karo
        //        }

        //        // 🔥 3. Nai availability insert karo
        //        foreach (var slot in model.slots)
        //        {
        //            // 🔥 Check duplicate (agar already exist karta hai to skip karo)
        //            bool exists = db.Schedules.Any(s =>
        //                s.babysitter_id == model.babysitter_id &&
        //                s.day == slot.day &&
        //                s.start_time == TimeSpan.Parse(slot.start_time) &&
        //                s.end_time == TimeSpan.Parse(slot.end_time));

        //            if (!exists)
        //            {
        //                var schedule = new Schedule
        //                {
        //                    babysitter_id = model.babysitter_id,
        //                    day = slot.day,
        //                    start_time = TimeSpan.Parse(slot.start_time),
        //                    end_time = TimeSpan.Parse(slot.end_time)
        //                };
        //                db.Schedules.Add(schedule);
        //            }
        //        }

        //        db.SaveChanges();
        //        return Ok(new { message = "Availability Saved Successfully", city = model.city });
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(ex.Message);
        //    }
        //}








        //[HttpPost]
        //[Route("SetAvailability")]
        //public IHttpActionResult SetAvailability(SetAvailabiltyModel model)
        //{
        //    try
        //    {
        //        // 🔥 1. Pehle babysitter ki city update karo
        //        var babysitter = db.Babysitters.Find(model.babysitter_id);
        //        if (babysitter != null && !string.IsNullOrEmpty(model.city))
        //        {
        //            babysitter.city = model.city;
        //        }

        //        // 🔥 2. Purani availability delete karo
        //        var existingSchedules = db.Schedules
        //            .Where(s => s.babysitter_id == model.babysitter_id)
        //            .ToList();

        //        foreach (var schedule in existingSchedules)
        //        {
        //            db.Schedules.Remove(schedule);
        //        }

        //        // 🔥 3. Nai availability insert karo
        //        foreach (var slot in model.slots)
        //        {
        //            // 🔥 IMPORTANT: Pehle C# mein TimeSpan parse karo
        //            TimeSpan start = TimeSpan.Parse(slot.start_time);
        //            TimeSpan end = TimeSpan.Parse(slot.end_time);

        //            // 🔥 Check duplicate (ab parse kiye huye values use karo)
        //            bool exists = db.Schedules.Any(s =>
        //                s.babysitter_id == model.babysitter_id &&
        //                s.day == slot.day &&
        //                s.start_time == start &&  // ✅ Parse kiya hua value
        //                s.end_time == end);       // ✅ Parse kiya hua value

        //            if (!exists)
        //            {
        //                var schedule = new Schedule
        //                {
        //                    babysitter_id = model.babysitter_id,
        //                    day = slot.day,
        //                    start_time = start,   // ✅ TimeSpan value
        //                    end_time = end        // ✅ TimeSpan value
        //                };
        //                db.Schedules.Add(schedule);
        //            }
        //        }

        //        db.SaveChanges();
        //        return Ok(new { message = "Availability Saved Successfully", city = model.city });
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(ex.Message);
        //    }
        //}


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








        [HttpPost]
        [Route("SetAvailability")]
        public IHttpActionResult SetAvailability(SetAvailabiltyModel model)
        {
            try
            {
                // 🔥 ========== VALIDATIONS (TOP PE) ==========

                // 1. Check if model is null
                if (model == null)
                {
                    return BadRequest("Model is null. Please send valid data.");
                }

                // 2. Check if babysitter_id is valid
                if (model.babysitter_id <= 0)
                {
                    return BadRequest("Invalid babysitter ID. Please login again.");
                }

                // 3. Check if city is provided
                if (string.IsNullOrEmpty(model.city))
                {
                    return BadRequest("City is required. Please enter your city.");
                }

                // 4. Check if slots are provided
                if (model.slots == null || model.slots.Count == 0)
                {
                    return BadRequest("Slots are missing. Please select at least one time slot.");
                }

                // 🔥 ========== LOGGING ==========
                System.Diagnostics.Debug.WriteLine($"===== SET AVAILABILITY START =====");
                System.Diagnostics.Debug.WriteLine($"Babysitter ID: {model.babysitter_id}");
                System.Diagnostics.Debug.WriteLine($"City: {model.city}");
                System.Diagnostics.Debug.WriteLine($"Slots Count: {model.slots.Count}");

                // 🔥 ========== 1. UPDATE BABYSITTER CITY ==========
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
                        // Validate slot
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

                        // Parse TimeSpan
                        TimeSpan start = TimeSpan.Parse(slot.start_time);
                        TimeSpan end = TimeSpan.Parse(slot.end_time);

                        // Check duplicate (though we already deleted old, still check)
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
                        insertedCount = insertedCount,
                        saveResult = saveResult,
                        warnings = errors
                    });
                }

                return Ok(new
                {
                    message = "Availability Saved Successfully ✅",
                    city = model.city,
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