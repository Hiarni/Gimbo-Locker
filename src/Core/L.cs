using System.Globalization;
using System.Windows.Markup;

namespace GimboLocker;

public enum UiLanguage { Auto, German, English }

/// <summary>Bilingual texts: <c>L.T("Deutsch", "English")</c>.</summary>
public static class L
{
    // read once at the start: the program changes the thread culture itself later on
    static readonly bool SystemGerman = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";

    public static bool German { get; private set; } = SystemGerman;
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(German ? "de-AT" : "en-GB");

    public static string T(string de, string en) => German ? de : en;

    public static void Set(UiLanguage language)
    {
        German = language == UiLanguage.Auto ? SystemGerman : language == UiLanguage.German;
        CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = Culture;
    }
}

/// <summary>The same in XAML: <c>{local:T 'Deutsch', 'English'}</c>.</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class T(string de, string en) : MarkupExtension
{
    [ConstructorArgument("de")] public string De { get; set; } = de;
    [ConstructorArgument("en")] public string En { get; set; } = en;
    public override object ProvideValue(IServiceProvider serviceProvider) => L.T(De, En);
}
