using System;

namespace Final_year_1_project_Api.Models
{
    // Kaam: cancel karne ka qaida ek jagah. Yahan badlein to poori app mein badal jata hai
    public static class CancelPolicy
    {
        public const int GraceHours = 1;        // accept ke itne ghante tak cancel bina fee
        public const decimal FeePercent = 70m;  // uske baad booking ki rakam ka itna hissa

        // Fee nikalta hai; note mein wajah likhta hai (screen par dikhane ke liye)
        public static decimal FeeFor(BabySitterBookingandBabyMinderFypEntities1 db, Hire h, out string note)
        {
            // Pending: abhi accept hi nahi hui
            if (h.status == "Pending")
            {
                note = "The request has not been accepted yet, so there is no fee.";
                return 0m;
            }

            // Accept ke fauran baad (grace period)
            DateTime? accepted = h.responded_at;
            if (accepted.HasValue && (DateTime.Now - accepted.Value).TotalHours <= GraceHours)
            {
                note = "Cancelled within " + GraceHours + " hour of acceptance, so there is no fee.";
                return 0m;
            }

            // Baaqi sab: booking ki rakam ka FeePercent
            decimal amount = JobHelper.AmountFor(db, h);
            decimal fee = Math.Round(amount * FeePercent / 100m, 0);
            note = FeePercent.ToString("0") + "% of the booking amount (Rs. " + amount.ToString("0") + ").";
            return fee;
        }
    }
}