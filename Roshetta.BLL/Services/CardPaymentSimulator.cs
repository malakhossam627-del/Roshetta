using System.Text.RegularExpressions;

namespace Roshetta.BLL.Services
{
    public record CardChargeResult(bool Approved, string Brand, string Last4, string? Error);

    /// <summary>
    /// TEST-MODE card payment for the academic prototype. It checks the card details and "charges" instantly,
    /// but no real gateway is called and no money moves. The card number, expiry and CVV are never stored:
    /// only the brand and the last 4 digits are kept on the payment record.
    /// A real release needs a licensed gateway (for example Paymob or Fawry) and PCI-DSS compliance.
    /// </summary>
    public static class CardPaymentSimulator
    {
        /// <summary>Standard test card that is always declined.</summary>
        public const string DeclinedTestCard = "4000000000000002";

        public static string Digits(string? value) => new string((value ?? string.Empty).Where(char.IsDigit).ToArray());

        public static string DetectBrand(string digits)
        {
            if (digits.StartsWith("4")) return "Visa";
            if (digits.Length >= 2 && int.TryParse(digits[..2], out var p2) && p2 >= 51 && p2 <= 55) return "Mastercard";
            if (digits.Length >= 4 && int.TryParse(digits[..4], out var p4) && p4 >= 2221 && p4 <= 2720) return "Mastercard";
            if (digits.StartsWith("5078")) return "Meeza";
            return "Card";
        }

        public static bool PassesLuhn(string digits)
        {
            var sum = 0;
            var alt = false;
            for (var i = digits.Length - 1; i >= 0; i--)
            {
                var n = digits[i] - '0';
                if (alt) { n *= 2; if (n > 9) n -= 9; }
                sum += n;
                alt = !alt;
            }
            return digits.Length > 0 && sum % 10 == 0;
        }

        /// <summary>Returns (field name, message) pairs. Empty when everything is valid.</summary>
        public static List<(string Field, string Message)> Validate(string? holder, string? number, string? expiry, string? cvv)
        {
            var errors = new List<(string, string)>();

            if (string.IsNullOrWhiteSpace(holder) || holder.Trim().Length < 3)
                errors.Add(("CardHolderName", "Enter the name written on the card."));

            var digits = Digits(number);
            if (digits.Length < 13 || digits.Length > 19 || !PassesLuhn(digits))
                errors.Add(("CardNumber", "Enter a valid card number."));

            var m = Regex.Match(expiry ?? string.Empty, @"^\s*(0[1-9]|1[0-2])\s*/\s*(\d{2})\s*$");
            if (!m.Success)
            {
                errors.Add(("CardExpiry", "Use the format MM/YY."));
            }
            else
            {
                var month = int.Parse(m.Groups[1].Value);
                var year = 2000 + int.Parse(m.Groups[2].Value);
                var lastDay = new DateTime(year, month, DateTime.DaysInMonth(year, month), 23, 59, 59);
                if (lastDay < DateTime.UtcNow)
                    errors.Add(("CardExpiry", "This card has expired."));
            }

            if (!Regex.IsMatch(cvv ?? string.Empty, @"^\d{3,4}$"))
                errors.Add(("CardCvv", "Enter the 3 or 4 digit security code."));

            return errors;
        }

        public static CardChargeResult Charge(string? number)
        {
            var digits = Digits(number);
            var brand = DetectBrand(digits);
            var last4 = digits.Length >= 4 ? digits[^4..] : digits;

            if (digits == DeclinedTestCard)
                return new CardChargeResult(false, brand, last4, "Your card was declined. Please try another card or pay on delivery.");

            return new CardChargeResult(true, brand, last4, null);
        }
    }
}
