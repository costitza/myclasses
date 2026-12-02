using System.ComponentModel.DataAnnotations;

namespace EventHub.Validations;

// Validare custom folosind un atribut personalizat (VEZI Curs 8 – Validări custom):
// data evenimentului trebuie să fie în viitor.
// Se folosește în model astfel: [FutureDateValidation] deasupra proprietății Date.
// Validarea se face doar pe server (nu are echivalent în jQuery Validation).
public class FutureDateValidation : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // lipsa valorii este verificată de atributul [Required]
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is DateTime date && date > DateTime.Now)
        {
            return ValidationResult.Success;
        }

        return new ValidationResult("Data evenimentului trebuie să fie în viitor");
    }
}
