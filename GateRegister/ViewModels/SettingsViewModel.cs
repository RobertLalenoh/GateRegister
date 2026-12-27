using System.ComponentModel.DataAnnotations;

namespace GateRegister.ViewModels;

/// <summary>The Settings page form.</summary>
public class SettingsViewModel
{
    // [Range] = only whole hours from 1 to 72 are accepted.
    [Display(Name = "Overstay alert after (hours)")]
    [Required(ErrorMessage = "Enter the number of hours.")]
    [Range(1, 72, ErrorMessage = "Enter a number of hours between 1 and 72.")]
    public int? OverstayHours { get; set; }

    // Shown next to the field; not posted back.
    public int DefaultOverstayHours { get; set; }

    // Errors from a failed CSV import, shown above the upload form.
    public List<string> ImportErrors { get; set; } = [];
}
