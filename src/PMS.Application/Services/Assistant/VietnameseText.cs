using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PMS.Application.Services.Assistant;

/// <summary>
/// Helpers for Vietnamese questions. Customers often type without accents and with chat abbreviations
/// ("huy dat cho dc ko"), while the help files are English. These helpers tell Vietnamese apart from English,
/// strip accents, and add the English help words for common Vietnamese parking terms, so the keyword part of the
/// search finds the right section even when the embedding of an accent-less question is weak.
/// </summary>
public static partial class VietnameseText
{
    /// <summary>
    /// Vietnamese parking terms (written without accents, as typed or after <see cref="StripAccents"/>) and the
    /// English words the help files use for them. Longer phrases are matched first.
    /// </summary>
    private static readonly (string Vietnamese, string English)[] Terms =
    [
        ("xoa tai khoan", "delete account deletion request"),
        ("xoa tk", "delete account deletion request"),
        ("tai khoan", "account"),
        ("tk", "account"),
        ("mat khau", "password"),
        ("mk", "password"),
        ("quen", "forgot"),
        ("dang ky", "create account register"),
        ("dang nhap", "sign in"),
        ("bi khoa", "locked account"),
        ("ho so", "profile"),
        ("so dien thoai", "phone number"),
        ("sdt", "phone number"),
        ("cccd", "citizen id"),
        ("can cuoc", "citizen id"),
        ("ca vet", "registration certificate papers"),
        ("giay to", "papers"),
        ("xac minh", "verification verify"),
        ("bien so", "plate"),
        ("dat cho", "booking book bay"),
        ("dat truoc", "book ahead booking"),
        ("dat lich", "scheduled booking"),
        ("theo lich", "scheduled booking"),
        ("giu cho", "hold bay held"),
        ("huy", "cancel cancelling"),
        ("doi gio", "change booking time"),
        ("tien coc", "deposit"),
        ("coc", "deposit"),
        ("hoan tien", "refund refunded"),
        ("hoan", "refund refunded"),
        ("boi thuong", "compensation"),
        ("nap vi", "top up wallet"),
        ("nap tien", "top up wallet"),
        ("rut tien", "withdraw wallet"),
        ("rut", "withdraw"),
        ("so du", "wallet balance"),
        ("lich su giao dich", "wallet history transactions"),
        ("lich su", "history"),
        ("vi xxiv", "wallet"),
        ("trong vi", "wallet"),
        ("bang vi", "wallet"),
        ("thanh toan", "pay payment"),
        ("tra tien", "pay payment"),
        ("bien lai", "receipt"),
        ("hoa don", "receipt"),
        ("gia", "price prices"),
        ("phi", "fee fees"),
        ("bao nhieu", "how much"),
        ("mien phi", "free"),
        ("lam tron", "rounded"),
        ("qua dem", "overnight daily cap"),
        ("tran", "daily cap"),
        ("theo luot", "per-entry price"),
        ("ve thang", "monthly passes"),
        ("tang gia", "prices change"),
        ("doi gia", "prices change"),
        ("phat", "penalty fee"),
        ("slot phat", "penalty bay"),
        ("cho phat", "penalty bay"),
        ("mat ve", "lost ticket"),
        ("ve giay", "paper ticket"),
        ("het cho", "lot is full"),
        ("day cho", "lot is full"),
        ("gan day", "almost full"),
        ("con cho", "free spaces"),
        ("cho trong", "free spaces"),
        ("vang lai", "walk-in"),
        ("xe may", "motorbike"),
        ("o to", "car"),
        ("oto", "car"),
        ("xe dap dien", "electric bikes"),
        ("xe dap", "bicycles"),
        ("tram sac", "electric vehicle charging"),
        ("xe dien", "electric vehicle"),
        ("den som", "arriving early"),
        ("som", "early"),
        ("den tre", "arriving late"),
        ("tre", "late"),
        ("qua gio", "after departure time late"),
        ("gio roi", "departure time"),
        ("roi bai", "leave"),
        ("ra khoi bai", "leave exit"),
        ("cong ra", "exit lane"),
        ("cong vao", "entry lane"),
        ("barie", "barrier"),
        ("camera", "camera plate"),
        ("bai xe", "parking lot"),
        ("bai", "lot"),
        ("dia chi", "address"),
        ("o dau", "where address"),
        ("duong di", "directions route"),
        ("chi duong", "directions route"),
        ("ban do", "map directions"),
        ("bao tri", "maintenance"),
        ("tam dong", "temporarily closed"),
        ("thong bao", "notifications"),
        ("nhac", "reminder"),
        ("du bao", "expected forecast"),
        ("dang co xe", "vehicle in it expected"),
        ("anh", "photos"),
        ("du lieu", "personal data"),
        ("rieng tu", "privacy"),
        ("nhan vien", "staff"),
        ("su co", "problem staff help"),
        ("xe gui lau", "parked for a long time"),
        ("gui lau", "parked for a long time"),
    ];

    /// <summary>
    /// Common Vietnamese words typed without accents, to recognise an accent-less Vietnamese question. Words that are
    /// also English ("a", "the", "ban", "mat") are left out so an English question is never taken for Vietnamese.
    /// </summary>
    [GeneratedRegex(@"\b(khong|ko|dc|duoc|bao nhieu|bnh|thi|sao|lam|gi|minh|toi|bai|xe|gui|tien|coc|"
        + @"dat|cho|huy|nap|rut|gia|phi|quen|vay|nhe|nha|oi|roi|trc|truoc|cua|nao|dau|nhu|tai khoan|mk)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AccentlessWords();

    [GeneratedRegex(@"[ăâđêôơưạảấầẩẫậắằẳẵặẹẻẽếềểễệỉịọỏốồổỗộớờởỡợụủứừửữựỳỵỷỹàáèéìíòóùúýãõĩũ]", RegexOptions.IgnoreCase)]
    private static partial Regex VietnameseLetters();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Words();

    /// <summary>True for Vietnamese, with accents or typed without them (at least two common Vietnamese words).</summary>
    public static bool IsVietnamese(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;
        if (VietnameseLetters().IsMatch(text))
            return true;
        return AccentlessWords().Matches(text).Count >= 2;
    }

    /// <summary>"Hủy đặt chỗ" becomes "huy dat cho": lower case, no accents, đ as d.</summary>
    public static string StripAccents(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;
        var decomposed = text.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var plain = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                plain.Append(c);
        return plain.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// The question followed by the English help words of the Vietnamese terms it contains, for the keyword search:
    /// "xoa tk dc ko" gives "xoa tk dc ko delete account deletion request".
    /// </summary>
    public static string WithEnglishTerms(string question)
    {
        if (string.IsNullOrWhiteSpace(question))
            return question ?? string.Empty;
        var plain = " " + string.Join(' ', Words().Matches(StripAccents(question)).Select(m => m.Value)) + " ";
        var added = new List<string>();
        foreach (var (vietnamese, english) in Terms.OrderByDescending(t => t.Vietnamese.Length))
        {
            var phrase = " " + vietnamese + " ";
            if (!plain.Contains(phrase, StringComparison.Ordinal))
                continue;
            added.Add(english);
            // A matched phrase is not matched again by a shorter term inside it ("tien coc" then "coc")
            plain = plain.Replace(phrase, " | ", StringComparison.Ordinal);
        }
        return added.Count == 0 ? question : question + " " + string.Join(' ', added);
    }
}
