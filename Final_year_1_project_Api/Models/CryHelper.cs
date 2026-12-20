using System;
using System.Collections.Generic;
using System.Linq;

namespace Final_year_1_project_Api.Models
{
    public static class CryHelper
    {
        public const int StepSeconds = 35;   // har bande ke paas alert itni der

        // Alert kis kis ko jayega, tarteeb se. "P:16" = parent, "F:5" = rishtedar (Stage 4B)
        public static List<string> BuildChain(BabySitterBookingandBabyMinderFypEntities1 db, int childId)
        {
            var chain = new List<string>();
            int? ownerId = db.Children.Where(c => c.child_id == childId).Select(c => c.parent_id).FirstOrDefault();
            if (ownerId == null || ownerId == 0) return chain;

            chain.Add("P:" + ownerId.Value);

            var partners = db.ParentLinks
                .Where(l => l.parent_id == ownerId.Value)
                .OrderBy(l => l.link_id)
                .Select(l => l.partner_id)
                .ToList();
            foreach (var p in partners) chain.Add("P:" + p);

            // Stage 4B: yahan rishtedar add honge


            // Emergency Guardians, is bachay ke liye, priority ke hisaab se
            var guardians = db.ChildGuardians
                .Where(g => g.child_id == childId && g.enabled)
                .OrderBy(g => g.priority).ThenBy(g => g.id)
                .Select(g => g.guardian_parent_id)
                .ToList();
            foreach (var g in guardians)
                if (!chain.Contains("P:" + g)) chain.Add("P:" + g);

            return chain;
        }


        // agar parent khud ko unavailable karna chahata through DND ya busy ho tou apna status update rakhny k lie taak usko alert na aye

        public static string EffectiveMode(BabySitterBookingandBabyMinderFypEntities1 db, int parentId)
        {
            var s = db.ParentStatus.Find(parentId);
            if (s == null || s.mode == "Available") return "Available";
            if (s.until_at != null && s.until_at < DateTime.Now) return "Available";   // muddat khatam
            return s.mode;   // Busy ya DND
        }

        // Alert ki asli tarteeb: DND wale nikal jate hain, Busy wale aakhir mein
        public static List<string> BuildAlertChain(BabySitterBookingandBabyMinderFypEntities1 db, int childId)
        {
            var normal = new List<string>();
            var busy = new List<string>();
            foreach (var key in BuildChain(db, childId))
            {
                int id = int.Parse(key.Substring(2));      // "P:16" se 16
                string mode = EffectiveMode(db, id);
                if (mode == "DND") continue;
                if (mode == "Busy") busy.Add(key); else normal.Add(key);
            }
            normal.AddRange(busy);
            return normal;
        }




        //Class ke andar ye naya method add karein (ye hire aur delete ke liye hai, jis mein rishtedar shamil nahi):
        // Malik ya linked parent: hire, clip delete jaise kaam kar sakta hai. Rishtedar nahi.
        public static bool CanManageChild(BabySitterBookingandBabyMinderFypEntities1 db, int parentId, int childId)
        {
            int? owner = db.Children.Where(c => c.child_id == childId).Select(c => c.parent_id).FirstOrDefault();
            if (owner == null) return false;
            if (owner.Value == parentId) return true;
            return db.ParentLinks.Any(l => l.parent_id == owner.Value && l.partner_id == parentId);
        }

        // Waqt guzarne par agle bande ko alert, aakhir mein Calming
        public static void Advance(BabySitterBookingandBabyMinderFypEntities1 db, CryEvent ev)
        {
            if (ev == null || ev.status != "Alerting") return;

            //int total = BuildChain(db, ev.child_id).Count;  

            int total = BuildAlertChain(db, ev.child_id).Count; //DND WAALY KAAM K LIE, BuildAlertChain
            if (total == 0)
            {
                ev.status = "Calming";
                db.SaveChanges();
                return;
            }

            bool changed = false;
            while (ev.status == "Alerting" && (DateTime.Now - ev.step_started_at).TotalSeconds >= StepSeconds)
            {
                ev.step += 1;
                ev.step_started_at = ev.step_started_at.AddSeconds(StepSeconds);
                if (ev.step >= total) { ev.status = "Calming"; ev.step = total; }
                changed = true;
            }
            if (changed) db.SaveChanges();
        }

        public static string CurrentRecipient(BabySitterBookingandBabyMinderFypEntities1 db, CryEvent ev)
        {
            if (ev == null || ev.status != "Alerting") return null;
            // var chain = BuildChain(db, ev.child_id);

            var chain = BuildAlertChain(db, ev.child_id); //DND waaly kaam k lie  BuildAlertChain


            return (ev.step >= 0 && ev.step < chain.Count) ? chain[ev.step] : null;
        }

        // Parent is bachay tak pahunch sakta hai? (owner ya linked partner)
        public static bool CanAccessChild(BabySitterBookingandBabyMinderFypEntities1 db, int parentId, int childId)
        {
            return BuildChain(db, childId).Contains("P:" + parentId);
        }



        // Is parent ko kin kin maaliko ka data dikhana hai: wo khud aur jis ne isay link kiya
        //for partner link k link partner main parnter ka bachy ka sab access kar saky
        public static List<int> FamilyOwnerIds(BabySitterBookingandBabyMinderFypEntities1 db, int parentId)
        {
            var ids = new List<int> { parentId };
            ids.AddRange(db.ParentLinks.Where(l => l.partner_id == parentId).Select(l => l.parent_id));
            return ids.Distinct().ToList();
        }
    }
}