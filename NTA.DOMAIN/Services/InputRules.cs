using System.Globalization;

namespace NTA.DOMAIN.Services;

/// <summary>
/// What people may type into the forms (QA round, 2026-12-16): names, email addresses, contact numbers, titles,
/// addresses, free text and passwords. One set of rules in the domain, used by every service that saves a form
/// (the desk app, NTA.API and the Provider Console), so no screen can skip one. Each check returns the message
/// to show, or null when the value is fine. Blank optional fields are fine; required ones say so.
/// </summary>
public static class InputRules
{
    public const int PersonNameMax = 100;
    public const int EmailMax = 200;
    public const int PhoneMax = 30;
    public const int MinPhoneDigits = 7;
    public const int MaxPhoneDigits = 15;   // the international (E.164) maximum
    public const int PasswordMin = 8;
    public const int PasswordMax = 128;
    public const int MinAge = 3;
    public const int MaxAge = 100;
    public const decimal MinWeightKg = 10;
    public const decimal MaxWeightKg = 250;

    // ------------------------------------------------------------------ names of people

    /// <summary>Characters a person's name may use besides letters: space, hyphen, apostrophes, period.</summary>
    public static bool IsNameSeparator(char c) => c is ' ' or '-' or '\'' or '’' or '.';

    /// <summary>A letter of any language, with its accents (José, Nuñez, Đặng).</summary>
    private static bool IsLetter(char c) =>
        char.IsLetter(c) || CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

    /// <summary>True when the character may be typed into a name field (used by the desk's typing guard too).</summary>
    public static bool IsNameCharacter(char c) => IsLetter(c) || IsNameSeparator(c);

    /// <summary>
    /// A person's name (first, last, guardian, staff member): letters, with spaces, hyphens, apostrophes and periods
    /// between them (Anne-Marie, O'Neil, Ma. Clara, Dela Cruz Jr.). No numbers or symbols; at least two letters.
    /// </summary>
    public static string? PersonName(string? value, string label, bool required = true, int max = PersonNameMax)
    {
        var v = value?.Trim() ?? "";
        if (v.Length == 0) return required ? $"{label} is required." : null;
        if (v.Length > max) return $"{label}: at most {max} characters.";
        if (v.Any(char.IsDigit)) return $"{label} can't contain numbers.";
        if (!v.All(IsNameCharacter)) return $"{label} can only contain letters, spaces, hyphens (-), apostrophes (') and periods (.).";
        if (!IsLetter(v[0])) return $"{label} must start with a letter.";
        if (v.Count(IsLetter) < 2) return $"{label} is too short.";
        for (var i = 1; i < v.Length; i++)
            if (IsNameSeparator(v[i]) && IsNameSeparator(v[i - 1]) && !(v[i] == ' ' && v[i - 1] == '.'))
                return $"{label} has two marks in a row: check the spelling.";
        return null;
    }

    // ------------------------------------------------------------------ email addresses

    /// <summary>Common misspellings of the big mail providers: the address can't reach anyone.</summary>
    private static readonly Dictionary<string, string> DomainTypos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gmail.con"] = "gmail.com", ["gmail.co"] = "gmail.com", ["gmail.cm"] = "gmail.com", ["gmail.om"] = "gmail.com",
        ["gmail.comm"] = "gmail.com", ["gmai.com"] = "gmail.com", ["gmial.com"] = "gmail.com", ["gamil.com"] = "gmail.com",
        ["gmal.com"] = "gmail.com", ["gnail.com"] = "gmail.com", ["gmaill.com"] = "gmail.com",
        ["yahoo.con"] = "yahoo.com", ["yaho.com"] = "yahoo.com", ["yahooo.com"] = "yahoo.com", ["yhoo.com"] = "yahoo.com",
        ["hotmail.con"] = "hotmail.com", ["hotmal.com"] = "hotmail.com", ["hotmial.com"] = "hotmail.com", ["hotmai.com"] = "hotmail.com",
        ["outlook.con"] = "outlook.com", ["outlok.com"] = "outlook.com", ["outloo.com"] = "outlook.com",
        ["icloud.con"] = "icloud.com", ["iclod.com"] = "icloud.com", ["icoud.com"] = "icloud.com"
    };

    private const string LocalSymbols = "!#$%&'*+/=?^_`{|}~.-";

    /// <summary>
    /// An email address that can actually receive mail: name@domain.tld with no spaces, one @, no leading, trailing
    /// or doubled dots, a domain made of proper parts and an ending of at least two letters (.com, .ph, .edu.ph).
    /// Misspelled big providers (gmail.con, gmial.com) are refused with the likely address.
    /// </summary>
    public static string? Email(string? value, string label = "Email address", bool required = false)
    {
        var v = value?.Trim() ?? "";
        if (v.Length == 0) return required ? $"{label} is required." : null;
        if (v.Length > EmailMax) return $"{label}: at most {EmailMax} characters.";
        var example = $"{label} is not valid: it should look like name@example.com.";
        if (v.Any(char.IsWhiteSpace)) return $"{label} can't contain spaces.";
        var at = v.IndexOf('@');
        if (at <= 0 || at != v.LastIndexOf('@') || at == v.Length - 1) return example;
        var local = v[..at];
        var domain = v[(at + 1)..];
        if (local.Length > 64 || !local.All(c => char.IsAsciiLetterOrDigit(c) || LocalSymbols.Contains(c))) return example;
        if (local.StartsWith('.') || local.EndsWith('.') || local.Contains("..")) return example;
        var parts = domain.Split('.');
        if (parts.Length < 2) return example;
        foreach (var part in parts)
            if (part.Length is 0 or > 63 || part.StartsWith('-') || part.EndsWith('-') || !part.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
                return example;
        var ending = parts[^1];
        if (ending.Length < 2 || !ending.All(char.IsAsciiLetter)) return example;
        if (DomainTypos.TryGetValue(domain, out var meant)) return $"{label}: check the part after @. Did you mean {local}@{meant}?";
        if (ending.Equals("con", StringComparison.OrdinalIgnoreCase)) return $"{label}: check the ending. Did you mean .com?";
        return null;
    }

    public static bool IsEmail(string? value) => Email(value) is null;

    // ------------------------------------------------------------------ contact numbers

    /// <summary>True when the character may be typed into a contact-number field.</summary>
    public static bool IsPhoneCharacter(char c) => char.IsAsciiDigit(c) || c is ' ' or '-' or '(' or ')' or '+';

    /// <summary>A contact number: digits with spaces, hyphens and brackets, + only first; 7 to 15 digits (0917 123 4567, +63 917 123 4567, (082) 234 5678).</summary>
    public static string? Phone(string? value, string label, bool required = false)
    {
        var v = value?.Trim() ?? "";
        if (v.Length == 0) return required ? $"{label} is required." : null;
        if (v.Length > PhoneMax) return $"{label}: at most {PhoneMax} characters.";
        if (v.Any(char.IsLetter)) return $"{label} can't contain letters.";
        if (!v.All(IsPhoneCharacter)) return $"{label} can only contain digits, spaces and + - ( ).";
        if (v.LastIndexOf('+') > 0) return $"{label}: + can only come first, as in +63 917 123 4567.";
        var digits = v.Count(char.IsAsciiDigit);
        if (digits < MinPhoneDigits) return $"{label} is too short: enter at least {MinPhoneDigits} digits.";
        if (digits > MaxPhoneDigits) return $"{label} is too long: at most {MaxPhoneDigits} digits.";
        return null;
    }

    /// <summary>
    /// The emergency contact: who to call and their number in one line ("Maria Cruz 0917 123 4567"), or just the
    /// number. It must hold a number of 7 to 15 digits; a name with it follows the name rules' characters.
    /// </summary>
    public static string? EmergencyContact(string? value, string label = "Emergency contact", int max = 200)
    {
        var v = value?.Trim() ?? "";
        if (v.Length == 0) return $"{label} is required.";
        if (v.Length > max) return $"{label}: at most {max} characters.";
        if (!v.All(c => IsNameCharacter(c) || IsPhoneCharacter(c) || c is ',' or '/' or ':'))
            return $"{label} can only contain a name and a number (letters, digits, spaces and + - ( ) , /).";
        var digits = v.Count(char.IsAsciiDigit);
        if (digits < MinPhoneDigits) return $"{label}: include a contact number of at least {MinPhoneDigits} digits, e.g. Maria Cruz 0917 123 4567.";
        if (digits > MaxPhoneDigits * 2) return $"{label}: give one or two numbers at most.";
        return null;
    }

    // ------------------------------------------------------------------ names of things, addresses, free text

    /// <summary>Punctuation a title may use (event, plan, item, campaign, offer, branch or club names).</summary>
    private const string TitlePunctuation = ".,'’\"“”&()-–—/#:;+%!?₱";

    /// <summary>
    /// The name of a thing (an event, a plan, an item, a campaign, an offer, a branch, the club): letters and
    /// numbers with common punctuation (Summer Promo 2026: 20% off, Belt test (Dec), Kids & Juniors). It must
    /// contain a letter; symbols such as &lt; &gt; { } [ ] \ | ^ ~ ` = * _ $ @ and emoji are refused.
    /// </summary>
    public static string? Title(string? value, string label, int max, bool required = true)
    {
        var v = value?.Trim() ?? "";
        if (v.Length == 0) return required ? $"{label} is required." : null;
        if (v.Length > max) return $"{label}: at most {max:#,##0} characters.";
        if (!v.Any(IsLetter)) return $"{label} must contain letters, not only numbers or symbols.";
        if (!v.All(c => IsLetter(c) || char.IsDigit(c) || c == ' ' || TitlePunctuation.Contains(c)))
            return $"{label} can only contain letters, numbers, spaces and common punctuation (. , ' & ( ) - / # : + % ! ?).";
        return null;
    }

    /// <summary>A street address: letters, numbers and common punctuation; at least one letter.</summary>
    public static string? Address(string? value, string label = "Address", int max = 500, bool required = false)
    {
        var v = value?.Trim() ?? "";
        if (v.Length == 0) return required ? $"{label} is required." : null;
        if (v.Length > max) return $"{label}: at most {max:#,##0} characters.";
        if (!v.Any(IsLetter)) return $"{label} must contain letters (a street, barangay or city).";
        if (!v.All(c => IsLetter(c) || char.IsDigit(c) || c is ' ' or '\r' or '\n' || TitlePunctuation.Contains(c)))
            return $"{label} can only contain letters, numbers, spaces and common punctuation (. , ' & ( ) - / # : + %).";
        return null;
    }

    /// <summary>
    /// Free text (notes, descriptions, reasons, email text): any characters people write, but not invisible control
    /// characters, and not only symbols. <paramref name="minLetters"/> asks for real words (a reason is "Wrong amount
    /// typed", not "x").
    /// </summary>
    public static string? Text(string? value, string label, int max, bool required = false, bool multiline = true, int minLetters = 0)
    {
        var v = value?.Trim() ?? "";
        if (v.Length == 0) return required ? $"{label} is required." : null;
        if (v.Length > max) return $"{label}: at most {max:#,##0} characters.";
        if (v.Any(c => char.IsControl(c) && !(multiline && c is '\r' or '\n' or '\t'))) return $"{label} contains characters that can't be saved (line breaks or control characters).";
        if (!v.Any(char.IsLetterOrDigit)) return $"{label} must contain words, not only symbols.";
        if (minLetters > 0 && v.Count(char.IsLetter) < minLetters) return $"{label} is too short: say it in a few words.";
        return null;
    }

    /// <summary>A reason staff must give (void, refund, cancel, override): real words, at most <paramref name="max"/> characters.</summary>
    public static string? Reason(string? value, string label = "Reason", int max = 500) =>
        Text(value, label, max, required: true, minLetters: 3);

    // ------------------------------------------------------------------ codes and passwords

    /// <summary>Passwords everyone guesses first (checked without letter case).</summary>
    private static readonly HashSet<string> CommonPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "password1", "password12", "password123", "passw0rd", "p@ssw0rd", "p@ssword1", "12345678", "123456789", "1234567890",
        "qwerty123", "qwertyui", "qwerty12", "abc12345", "abcd1234", "1q2w3e4r", "iloveyou1", "admin123", "admin1234", "welcome1",
        "welcome123", "letmein1", "taekwondo1", "taekwondo123", "changeme1", "11111111", "00000000", "asdf1234", "zaq12wsx"
    };

    /// <summary>
    /// A sign-in password: 8 to 128 characters with at least one letter and one number, not a password everyone
    /// guesses first, and not the person's email name. (Long passphrases are welcome; symbols are optional.)
    /// </summary>
    public static string? Password(string? value, string? email = null, string label = "Password")
    {
        var v = value ?? "";
        if (v.Length < PasswordMin) return $"{label}: at least {PasswordMin} characters.";
        if (v.Length > PasswordMax) return $"{label}: at most {PasswordMax} characters.";
        if (!v.Any(char.IsLetter) || !v.Any(char.IsDigit)) return $"{label}: use at least one letter and one number.";
        if (v.Distinct().Count() < 4) return $"{label}: too easy to guess (too many repeated characters).";
        if (CommonPasswords.Contains(v)) return $"{label}: too easy to guess (one of the most common passwords).";
        var name = email?.Split('@')[0] ?? "";
        if (name.Length >= 4 && v.Contains(name, StringComparison.OrdinalIgnoreCase)) return $"{label} can't contain your email name.";
        return null;
    }

    // ------------------------------------------------------------------ dates and measurements of people

    /// <summary>A birthdate: not in the future, and an age the club can train (3 to 100).</summary>
    public static string? Birthdate(DateOnly birthdate, DateOnly today)
    {
        if (birthdate == default) return "Birthdate is required.";
        if (birthdate > today) return "Birthdate cannot be in the future.";
        var age = AthleteRules.ComputeAge(birthdate, today);
        if (age < MinAge) return $"Birthdate: the athlete must be at least {MinAge} years old.";
        if (age > MaxAge) return $"Birthdate: check the year (that is over {MaxAge} years ago).";
        return null;
    }

    /// <summary>A body weight in kilograms: 10 to 250.</summary>
    public static string? WeightKg(decimal kg)
    {
        if (kg <= 0) return "Weight (kg) must be greater than zero.";
        if (kg < MinWeightKg || kg > MaxWeightKg) return $"Weight (kg): enter between {MinWeightKg:0} and {MaxWeightKg:0} kg.";
        return null;
    }

    /// <summary>Adds the message when there is one (keeps the services' validation lists short).</summary>
    public static void AddIf(this List<string> errors, string? problem)
    {
        if (problem is not null) errors.Add(problem);
    }
}
