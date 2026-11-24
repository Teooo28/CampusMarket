using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace CampusMarket.Helpers
{
    public static class EnumExtensions
    {
        // Returns the [Display(Name = "...")] text of an enum value, or its name if there is no attribute.
        public static string GetDisplayName(this Enum value)
        {
            var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
            var display = member?.GetCustomAttribute<DisplayAttribute>();
            return display?.GetName() ?? value.ToString();
        }
    }
}
