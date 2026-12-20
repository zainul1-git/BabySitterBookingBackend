using Final_year_1_project_Api.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Cors;

namespace Final_year_1_project_Api.Controllers
{
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/Family")]
    public class FamilyController : ApiController
    {

        static readonly Random rnd = new Random();
        const string CodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        static string NewCode()
        {
            var sb = new System.Text.StringBuilder();
            lock (rnd) { for (int i = 0; i < 6; i++) sb.Append(CodeChars[rnd.Next(CodeChars.Length)]); }
            return sb.ToString();
        }

        static List<int> ParseIds(string s)
        {
            var list = new List<int>();
            foreach (var part in (s ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int n;
                if (int.TryParse(part.Trim(), out n) && n > 0) list.Add(n);
            }
            return list;
        }


        // Invite code banana
// POST /api/Family/GenerateInvite?ownerId=16&role=Guardian&relationship=Aunt&childIds=8,9
[HttpPost]
[Route("GenerateInvite")]
public HttpResponseMessage GenerateInvite(int ownerId, string role, string relationship, string childIds = "")
        {
            try
            {
                if (role != "CoParent" && role != "Guardian")
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Role must be CoParent or Guardian");

                relationship = (relationship ?? "").Trim();
                if (relationship.Length == 0)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Choose a relationship");

                string idsToSave = null;
                if (role == "Guardian")
                {
                    var wanted = ParseIds(childIds);
                    var mine = db.Children
                        .Where(c => c.parent_id == ownerId && wanted.Contains(c.child_id))
                        .Select(c => c.child_id).ToList();
                    if (mine.Count == 0)
                        return Request.CreateResponse(HttpStatusCode.BadRequest, "Select at least one of your children");
                    idsToSave = string.Join(",", mine);
                }

                string code;
                do { code = NewCode(); } while (db.FamilyInvites.Any(i => i.code == code));

                var inv = new FamilyInvite
                {
                    owner_id = ownerId,
                    code = code,
                    role = role,
                    relationship = relationship,
                    child_ids = idsToSave,
                    created_at = DateTime.Now,
                    expires_at = DateTime.Now.AddHours(24)
                };
                db.FamilyInvites.Add(inv);
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { code = code, expires_at = inv.expires_at });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }


        // Code daalne se pehle dekhna ke kis ka hai (Review Code)
        // GET /api/Family/ReviewInvite?code=ABC123
        [HttpGet]
        [Route("ReviewInvite")]
        public HttpResponseMessage ReviewInvite(string code)
        {
            try
            {
                code = (code ?? "").Trim().ToUpper();
                var inv = db.FamilyInvites.FirstOrDefault(i => i.code == code);
                if (inv == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Invalid code");
                if (inv.used_at != null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This code has already been used");
                if (inv.expires_at < DateTime.Now)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This code has expired");

                string owner = db.Parents.Where(p => p.parent_id == inv.owner_id).Select(p => p.full_name).FirstOrDefault();
                var ids = ParseIds(inv.child_ids);
                var childNames = db.Children.Where(c => ids.Contains(c.child_id)).Select(c => c.name).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, new
                {
                    owner_name = owner,
                    role = inv.role,
                    relationship = inv.relationship,
                    children = childNames
                });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }


        // Code se judna
        // POST /api/Family/JoinInvite?code=ABC123&parentId=20
        [HttpPost]
        [Route("JoinInvite")]
        public HttpResponseMessage JoinInvite(string code, int parentId)
        {
            try
            {
                code = (code ?? "").Trim().ToUpper();
                var inv = db.FamilyInvites.FirstOrDefault(i => i.code == code);
                if (inv == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Invalid code");
                if (inv.used_at != null)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This code has already been used");
                if (inv.expires_at < DateTime.Now)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "This code has expired");
                if (inv.owner_id == parentId)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "You cannot join your own invitation");

                if (inv.role == "CoParent")
                {
                    if (!db.ParentLinks.Any(l => l.parent_id == inv.owner_id && l.partner_id == parentId))
                        db.ParentLinks.Add(new ParentLink { parent_id = inv.owner_id, partner_id = parentId, relationship = inv.relationship });
                }
                else
                {
                    foreach (int childId in ParseIds(inv.child_ids))
                    {
                        if (db.ChildGuardians.Any(g => g.child_id == childId && g.guardian_parent_id == parentId)) continue;
                        int? max = db.ChildGuardians.Where(g => g.child_id == childId).Max(g => (int?)g.priority);
                        db.ChildGuardians.Add(new ChildGuardian
                        {
                            child_id = childId,
                            guardian_parent_id = parentId,
                            relationship = inv.relationship,
                            priority = (max ?? 0) + 1,
                            enabled = true
                        });
                        db.SaveChanges();
                    }
                }

                inv.used_by = parentId;
                inv.used_at = DateTime.Now;
                db.SaveChanges();

                string owner = db.Parents.Where(p => p.parent_id == inv.owner_id).Select(p => p.full_name).FirstOrDefault();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Joined", owner_name = owner, role = inv.role, relationship = inv.relationship });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }


        // Family screen ki list: meri taraf se kaun jura, aur main kis ki guardian hun
// GET /api/Family/People?parentId=16
[HttpGet]
[Route("People")]
        public HttpResponseMessage People(int parentId)
        {
            try
            {
                var coParents = db.ParentLinks
                    .Where(l => l.parent_id == parentId)
                    .Select(l => new
                    {
                        l.link_id,
                        l.partner_id,
                        l.relationship,
                        name = db.Parents.Where(p => p.parent_id == l.partner_id).Select(p => p.full_name).FirstOrDefault(),
                        email = db.Parents.Where(p => p.parent_id == l.partner_id).Select(p => p.email).FirstOrDefault()
                    }).ToList();

                var guardians = (from g in db.ChildGuardians
                                 join c in db.Children on g.child_id equals c.child_id
                                 where c.parent_id == parentId
                                 orderby g.child_id, g.priority
                                 select new
                                 {
                                     g.id,
                                     g.child_id,
                                     child_name = c.name,
                                     g.guardian_parent_id,
                                     g.relationship,
                                     g.priority,
                                     g.enabled,
                                     name = db.Parents.Where(p => p.parent_id == g.guardian_parent_id).Select(p => p.full_name).FirstOrDefault()
                                 }).ToList();

                var guarding = (from g in db.ChildGuardians
                                join c in db.Children on g.child_id equals c.child_id
                                where g.guardian_parent_id == parentId
                                select new
                                {
                                    g.child_id,
                                    child_name = c.name,
                                    g.relationship,
                                    owner_name = db.Parents.Where(p => p.parent_id == c.parent_id).Select(p => p.full_name).FirstOrDefault()
                                }).ToList();

                return Request.CreateResponse(HttpStatusCode.OK, new { co_parents = coParents, guardians = guardians, guarding = guarding });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // POST /api/Family/RemoveGuardian?ownerId=16&id=3
        [HttpPost]
        [Route("RemoveGuardian")]
        public HttpResponseMessage RemoveGuardian(int ownerId, int id)
        {
            try
            {
                var g = db.ChildGuardians.FirstOrDefault(x => x.id == id);
                if (g == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Not found");
                if (!db.Children.Any(c => c.child_id == g.child_id && c.parent_id == ownerId))
                    return Request.CreateResponse(HttpStatusCode.Forbidden, "Not allowed");

                db.ChildGuardians.Remove(g);
                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Removed" });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }


        BabySitterBookingandBabyMinderFypEntities1 db = new BabySitterBookingandBabyMinderFypEntities1();

        static string Unwrap(Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg = inner.Message; inner = inner.InnerException; }
            return msg;
        }

        // POST /api/Family/AddPartner?parentId=16&email=dad@gmail.com
        [HttpPost]
        [Route("AddPartner")]
        public HttpResponseMessage AddPartner(int parentId, string email)
        {
            try
            {
                email = (email ?? "").Trim().ToLower();
                var partner = db.Parents.FirstOrDefault(p => p.email.ToLower() == email);

                if (partner == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "No parent account with this email. Ask them to sign up first.");
                if (partner.parent_id == parentId)
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "You cannot link yourself.");
                if (db.ParentLinks.Any(l => l.parent_id == parentId && l.partner_id == partner.parent_id))
                    return Request.CreateResponse(HttpStatusCode.BadRequest, "Already linked.");

                db.ParentLinks.Add(new ParentLink { parent_id = parentId, partner_id = partner.parent_id });
                db.SaveChanges();

                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Linked", name = partner.full_name });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // GET /api/Family/Partners?parentId=16
        [HttpGet]
        [Route("Partners")]
        public HttpResponseMessage Partners(int parentId)
        {
            try
            {
                var list = db.ParentLinks
                    .Where(l => l.parent_id == parentId)
                    .OrderBy(l => l.link_id)
                    .Select(l => new
                    {
                        l.link_id,
                        l.partner_id,
                        name = db.Parents.Where(p => p.parent_id == l.partner_id).Select(p => p.full_name).FirstOrDefault(),
                        email = db.Parents.Where(p => p.parent_id == l.partner_id).Select(p => p.email).FirstOrDefault()
                    })
                    .ToList();
                return Request.CreateResponse(HttpStatusCode.OK, list);
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }

        // POST /api/Family/RemovePartner?parentId=16&linkId=2
        [HttpPost]
        [Route("RemovePartner")]
        public HttpResponseMessage RemovePartner(int parentId, int linkId)
        {
            try
            {
                var link = db.ParentLinks.FirstOrDefault(l => l.link_id == linkId && l.parent_id == parentId);
                if (link == null)
                    return Request.CreateResponse(HttpStatusCode.NotFound, "Link not found");

                db.ParentLinks.Remove(link);
                db.SaveChanges();
                return Request.CreateResponse(HttpStatusCode.OK, new { message = "Removed" });
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, Unwrap(ex));
            }
        }
    }
}