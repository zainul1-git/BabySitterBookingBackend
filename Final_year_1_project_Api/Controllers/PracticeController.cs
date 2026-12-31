// =====================================================================================
// Controllers/PracticeController.cs : PRACTICE LAB ka poora backend
// Har hissay ke upar likha hai ke wo kis SABAQ ka hai. Sabaq ke hisaab se ek ek hissa khud type karein.
// =====================================================================================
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
    // SABAQ 5: app se JSON mein aane wale data ka naksha (jo app bhejti hai, usi naam ki properties)
    public class PracticeAddModel
    {
        public string name { get; set; }
        public int category_id { get; set; }
        public decimal price { get; set; }
        public string image_url { get; set; }
    }

    // SABAQ 7: Card 2 ka jawab
    public class PracticeReplyModel
    {
        public int item_id { get; set; }
        public string text { get; set; }
    }

    [EnableCors(origins: "*", headers: "*", methods: "*")]   // app ko is server se baat karne ki ijazat
    [RoutePrefix("api/Practice")]                            // address ka pehla hissa: /api/Practice
    public class PracticeController : ApiController
    {
        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        // -------------------------------------------------------------------------
        // SABAQ 2 aur SABAQ 8: items ki list (search, filter, sort ke saath)
        // Saare parameter OPTIONAL hain: kuch na likhein to saare items aate hain.
        // GET /api/Practice/Items
        // GET /api/Practice/Items?search=ted&categoryId=1&minPrice=500&maxPrice=1000&status=Sent&sort=price_desc
        // -------------------------------------------------------------------------
        [HttpGet]
        [Route("Items")]
        public HttpResponseMessage Items(string search = "", int categoryId = 0, decimal minPrice = 0,
                                         decimal maxPrice = 0, string status = "", string sort = "newest")
        {
            try
            {
                // SQL ka JOIN: item ke saath category ka naam. Abhi sirf "sawal" ban raha hai, SQL ToList() par chalti hai
                var q = from i in db.PracticeItems
                        join c in db.PracticeCategories on i.category_id equals c.category_id
                        select new { i, c };

                // SABAQ 8: har filter ek WHERE ban jata hai (SQL mein AND se jurta hai)
                if (!string.IsNullOrWhiteSpace(search))
                {
                    string s = search.Trim();
                    q = q.Where(x => x.i.name.Contains(s));          // SQL: name LIKE '%ted%'
                }
                if (categoryId > 0) q = q.Where(x => x.i.category_id == categoryId);
                if (minPrice > 0) q = q.Where(x => x.i.price >= minPrice);
                if (maxPrice > 0) q = q.Where(x => x.i.price <= maxPrice);
                if (!string.IsNullOrEmpty(status)) q = q.Where(x => x.i.status == status);

                // SABAQ 8: tarteeb (ORDER BY ASC / DESC)
                switch (sort)
                {
                    case "price_asc": q = q.OrderBy(x => x.i.price); break;            // sasti pehle
                    case "price_desc": q = q.OrderByDescending(x => x.i.price); break; // mehngi pehle
                    case "name_asc": q = q.OrderBy(x => x.i.name); break;              // A se Z
                    default: q = q.OrderByDescending(x => x.i.item_id); break;         // naya pehle
                }

                var list = q.Select(x => new
                {
                    x.i.item_id,
                    x.i.name,
                    x.i.price,
                    x.i.image_url,
                    x.i.status,
                    x.i.reply_text,
                    x.i.category_id,
                    category = x.c.name
                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, list);   // 200 aur JSON
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // -------------------------------------------------------------------------
        // SABAQ 4: dropdown ki list (database se)
        // GET /api/Practice/Categories
        // -------------------------------------------------------------------------
        [HttpGet]
        [Route("Categories")]
        public HttpResponseMessage Categories()
        {
            try
            {
                var list = db.PracticeCategories.OrderBy(c => c.name)
                             .Select(c => new { c.category_id, c.name }).ToList();
                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // -------------------------------------------------------------------------
        // SABAQ 5: button se naya item bhejna (POST, data JSON body mein)
        // POST /api/Practice/AddItem   { "name": "...", "category_id": 1, "price": 500, "image_url": "..." }
        // -------------------------------------------------------------------------
        [HttpPost]
        [Route("AddItem")]
        public HttpResponseMessage AddItem(PracticeAddModel m)
        {
            try
            {
                if (m == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is missing");

                // SERVER HAMESHA KHUD JAANCHTA HAI (app ki jaanch par bharosa nahi)
                string name = (m.name ?? "").Trim();
                if (name.Length < 2 || name.Length > 100)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Name must be 2 to 100 letters.");
                if (m.price <= 0)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Price must be more than 0.");
                if (!db.PracticeCategories.Any(c => c.category_id == m.category_id))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Please choose a category.");

                string image = (m.image_url ?? "").Trim();
                if (image.Length > 300) image = image.Substring(0, 300);

                var item = new PracticeItem
                {
                    name = name,
                    category_id = m.category_id,
                    price = m.price,
                    image_url = image.Length == 0 ? null : image,
                    status = "Draft",
                    created_at = DateTime.Now
                };
                db.PracticeItems.Add(item);   // INSERT ki tayyari
                db.SaveChanges();             // asli INSERT yahan chalta hai

                return Request.CreateResponse(HttpStatusCode.OK, new { item_id = item.item_id });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // -------------------------------------------------------------------------
        // SABAQ 7: Card 1 se Card 2 ko bhejna (status Draft se Sent)
        // POST /api/Practice/Send?itemId=3
        // -------------------------------------------------------------------------
        [HttpPost]
        [Route("Send")]
        public HttpResponseMessage Send(int itemId)
        {
            try
            {
                var item = db.PracticeItems.Find(itemId);
                if (item == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Item not found");
                if (item.status != "Draft")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This item was already sent.");

                item.status = "Sent";
                item.reply_text = null;
                db.SaveChanges();   // UPDATE
                return Request.CreateResponse(HttpStatusCode.OK, new { status = item.status });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // -------------------------------------------------------------------------
        // SABAQ 7: Card 2 ka jawab wapas Card 1 ko (status Sent se Received)
        // POST /api/Practice/Reply   { "item_id": 3, "text": "Thanks" }
        // -------------------------------------------------------------------------
        [HttpPost]
        [Route("Reply")]
        public HttpResponseMessage Reply(PracticeReplyModel m)
        {
            try
            {
                if (m == null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Data is missing");

                string text = (m.text ?? "").Trim();
                if (text.Length < 2)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Please write a reply.");
                if (text.Length > 200) text = text.Substring(0, 200);

                var item = db.PracticeItems.Find(m.item_id);
                if (item == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Item not found");
                if (item.status != "Sent")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Only a sent item can be answered.");

                item.reply_text = text;
                item.status = "Received";
                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { status = item.status });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }

        // -------------------------------------------------------------------------
        // SABAQ 5 (mashq): item hatana. DELETE ki jagah POST isliye ke phone ki fetch mein aasan hai
        // POST /api/Practice/Delete?itemId=3
        // -------------------------------------------------------------------------
        [HttpPost]
        [Route("Delete")]
        public HttpResponseMessage Delete(int itemId)
        {
            try
            {
                var item = db.PracticeItems.Find(itemId);
                if (item == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Item not found");
                db.PracticeItems.Remove(item);
                db.SaveChanges();   // DELETE
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Deleted" });
            }
            catch (Exception ex) { return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex)); }
        }


        [HttpPost]
        [Route("UploadImage")]
        public HttpResponseMessage UploadImage()
        {
            try
            {
                var req = System.Web.HttpContext.Current.Request;
                if (req.Files.Count == 0)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "No image file received.");

                var file = req.Files[0];
                var ext = System.IO.Path.GetExtension(file.FileName).ToLower();
                var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                if (!allowed.Contains(ext))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Only JPG, PNG, or WEBP allowed.");

                var folder = req.MapPath("~/Images");
                System.IO.Directory.CreateDirectory(folder);

                var fileName = "practice_" + Guid.NewGuid().ToString("N") + ext;
                var fullPath = System.IO.Path.Combine(folder, fileName);
                file.SaveAs(fullPath);

                return Request.CreateResponse(HttpStatusCode.OK, new { image_url = "/Images/" + fileName });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }
    }
}