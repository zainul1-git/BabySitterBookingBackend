using System.Collections.Generic;
using System.Linq;

namespace Final_year_1_project_Api.Models
{
    // Kaam: cancel fee ke baare mein sawal: kitni baaqi hai, aur nayi request par rok
    public static class FeeHelper
    {
        // Is shakhs par kitni fee baaqi hai (Unpaid ya Disputed). Parent ke liye poori family ka hisaab
        public static decimal OwedBy(BabySitterBookingandBabyMinderFypEntities1 db, string role, int userId)
        {
            var ids = new List<int>();
            if (role == "Parent") ids.AddRange(CryHelper.FamilyOwnerIds(db, userId));
            else ids.Add(userId);

            var amounts = db.CancellationFees
                .Where(f => f.payer_role == role && ids.Contains(f.payer_id) &&
                            (f.status == "Unpaid" || f.status == "Disputed"))
                .Select(f => f.amount).ToList();
            return amounts.Sum();
        }

        // null = koi fee baaqi nahi; warna rokne ki wajah
        public static string BlockReason(BabySitterBookingandBabyMinderFypEntities1 db, string role, int userId, string action)
        {
            decimal owed = OwedBy(db, role, userId);
            if (owed <= 0) return null;
            return "You have an unpaid cancellation fee of Rs. " + owed.ToString("0") +
                   ". Please pay it before " + action + ".";
        }
    }
}