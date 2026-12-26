using System;
using System.Globalization;
using System.Linq;

namespace Final_year_1_project_Api.Models
{
    public static class CancelHelper
    {
        //cancel ka poora kaam ek jagah, taake normal cancel aur emergency chhutti dono wohi qaida istemal karein
        static string Hm(TimeSpan t)
        {
            return new DateTime(2000, 1, 1).Add(t).ToString("h:mm tt", CultureInfo.InvariantCulture);
        }

        // Kaam: ek job cancel karna: status, wajah, fee ka record, doosri taraf ko notice.
        // SaveChanges bulane wala karta hai (taake kai jobs ek saath save ho sakein)
        public static decimal CancelAndNotify(BabySitterBookingandBabyMinderFypEntities1 db,
            Hire h, string role, string reason, bool urgent)
        {
            // fee PEHLE nikalo (status badalne se pehle)
            string note;
            decimal fee = CancelPolicy.FeeFor(db, h, out note);

            h.status = "Cancelled";
            h.cancelled_by = role;
            h.cancel_reason = reason;
            h.cancelled_at = DateTime.Now;

            int pid = (int)h.parent_id;
            int sid = (int)h.babysitter_id;
            bool byParent = role == "Parent";

            // fee ka record: cancel karne wala doosri taraf ko dega
            if (fee > 0)
            {
                db.CancellationFees.Add(new CancellationFee
                {
                    hire_id = h.hire_id,
                    payer_role = byParent ? "Parent" : "Babysitter",
                    payer_id = byParent ? pid : sid,
                    receiver_role = byParent ? "Babysitter" : "Parent",
                    receiver_id = byParent ? sid : pid,
                    amount = fee,
                    status = "Unpaid",
                    created_at = DateTime.Now
                });
            }

            // doosri taraf ko khabar
            string parentName = db.Parents.Where(p => p.parent_id == pid).Select(p => p.full_name).FirstOrDefault() ?? "The parent";
            string sitterName = db.Babysitters.Where(b => b.babysitter_id == sid).Select(b => b.full_name).FirstOrDefault() ?? "The babysitter";
            string when = ((DateTime)h.date).ToString("d MMM", CultureInfo.InvariantCulture) + ", " +
                          Hm((TimeSpan)h.start_time) + " to " + Hm((TimeSpan)h.end_time);

            if (byParent)
            {
                string body = parentName + " cancelled the booking on " + when + ". Reason: " + reason;
                if (fee > 0) body += ". You will receive Rs. " + fee.ToString("0") + " as a cancellation fee";
                JobHelper.AddNotice(db, "Babysitter", sid, "Booking cancelled by the parent", body, h.hire_id);
            }
            else
            {
                string body = urgent
                    ? sitterName + " has an emergency and cannot do your booking on " + when + ". Reason: " + reason
                    : sitterName + " cannot do your booking on " + when + ". Reason: " + reason;
                if (fee > 0) body += ". She owes you Rs. " + fee.ToString("0") + " as a cancellation fee";
                body += ". Please book another babysitter.";
                JobHelper.AddNotice(db, "Parent", pid,
                    urgent ? "Urgent: babysitter cannot make it" : "Babysitter cancelled your booking", body, h.hire_id);
            }
            return fee;
        }
    }
}