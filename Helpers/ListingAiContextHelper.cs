using System.Globalization;
using System.Text;
using CampusMarket.Models;

namespace CampusMarket.Helpers
{
    public static class ListingAiContextHelper
    {
        // Formats public listing details and seller FAQs into a structured context block for the AI Assistant prompt.
        public static string BuildListingContext(Listing listing)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Title: {listing.Title}");
            sb.AppendLine($"Category: {listing.Category?.Name ?? "Uncategorized"}");
            sb.AppendLine($"Price: {listing.Price.ToString("0.00", CultureInfo.InvariantCulture)} RON");
            sb.AppendLine($"Condition: {listing.Condition.GetDisplayName()}");
            sb.AppendLine($"Availability: {(listing.Stock > 0 ? $"In stock ({listing.Stock} available)" : "Out of stock")}");
            sb.AppendLine($"Description: {listing.Description}");
            sb.AppendLine();
            sb.AppendLine("Frequently Asked Questions (FAQ):");
            sb.Append(FormatFaqs(listing.Faqs));

            return sb.ToString().TrimEnd();
        }

        public static string FormatFaqs(IEnumerable<Faq>? faqs)
        {
            var orderedFaqs = faqs?.OrderBy(f => f.Id).ToList();
            if (orderedFaqs == null || orderedFaqs.Count == 0)
            {
                return "No FAQs provided by the seller.";
            }

            var sb = new StringBuilder();
            for (var i = 0; i < orderedFaqs.Count; i++)
            {
                sb.AppendLine($"{i + 1}. Q: {orderedFaqs[i].Question}");
                sb.AppendLine($"   A: {orderedFaqs[i].Answer}");
            }

            return sb.ToString().TrimEnd();
        }
    }
}