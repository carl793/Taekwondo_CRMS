using System.Runtime.CompilerServices;
using NTA.DOMAIN.Services;

namespace NTA_CRMS.UI;

/// <summary>
/// Typing guards for the form fields (QA round, 2026-12-16). Every rule is checked by the services when a form is
/// saved (NTA.DOMAIN InputRules), whatever screen sent it; these guards only stop the common mistakes while typing,
/// at the field: a digit or symbol in a name, a letter in a contact number, a space in an email address. The key is
/// refused and a short tip under the field says why. An email address is checked as soon as the field is left, so a
/// typo such as "gmail.con" is pointed out before Save.
/// </summary>
internal static class InputGuard
{
    private static readonly ConditionalWeakTable<Form, ToolTip> Tips = new();

    /// <summary>First, last, guardian and staff names: letters with spaces, hyphens, apostrophes and periods.</summary>
    public static void Names(params TextBox[] boxes) =>
        Guard(boxes, InputRules.IsNameCharacter, InputRules.PersonNameMax,
            "Names use letters only, with spaces, hyphens (-), apostrophes (') and periods (.). Numbers and symbols aren't allowed.");

    /// <summary>Contact numbers: digits, spaces and + - ( ), with + only first.</summary>
    public static void Phones(params TextBox[] boxes) =>
        Guard(boxes, InputRules.IsPhoneCharacter, InputRules.PhoneMax,
            "Contact numbers use digits, spaces and + - ( ) only, e.g. 0917 123 4567 or +63 917 123 4567.", plusFirst: true);

    /// <summary>The emergency contact: a name and a number in one line.</summary>
    public static void EmergencyContacts(params TextBox[] boxes) =>
        Guard(boxes, c => InputRules.IsNameCharacter(c) || InputRules.IsPhoneCharacter(c) || c is ',' or '/' or ':', 200,
            "Write who to call and their number, e.g. Maria Cruz 0917 123 4567. Symbols such as @ # * aren't allowed.");

    /// <summary>Email addresses: no spaces while typing; the whole address is checked when the field is left.</summary>
    public static void Emails(params TextBox[] boxes)
    {
        Guard(boxes, c => !char.IsWhiteSpace(c), InputRules.EmailMax, "Email addresses can't contain spaces.");
        foreach (var box in boxes)
            box.Leave += (_, _) =>
            {
                if (box.ReadOnly || !box.Enabled) return;
                if (InputRules.Email(box.Text) is { } problem) Show(box, problem);
            };
    }

    private static void Guard(TextBox[] boxes, Func<char, bool> allowed, int max, string tip, bool plusFirst = false)
    {
        foreach (var box in boxes)
        {
            if (box.MaxLength > max) box.MaxLength = max;   // a new TextBox allows 32,767 characters
            box.KeyPress += (_, e) =>
            {
                if (char.IsControl(e.KeyChar)) return;   // Backspace, Enter, Ctrl+C / V / X / A
                var ok = allowed(e.KeyChar) && !(plusFirst && e.KeyChar == '+' && (box.SelectionStart > 0 || box.Text.Contains('+')));
                if (ok) return;
                e.Handled = true;
                Show(box, tip);
            };
        }
    }

    /// <summary>A short tip just under the field (it closes by itself, or when the next key is accepted).</summary>
    private static void Show(TextBox box, string text)
    {
        if (box.FindForm() is not { } form || !box.IsHandleCreated) return;
        var tip = Tips.GetValue(form, f =>
        {
            var t = new ToolTip { UseAnimation = false, UseFading = false };
            f.Disposed += (_, _) => t.Dispose();
            return t;
        });
        tip.Show(text, box, 0, box.Height + 2, 4000);
    }
}
