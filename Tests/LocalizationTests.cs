using System.Globalization;
using System.Text.Json;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Serilog.Core;

using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Resources;
using StudentsDistribution.Server.Services;

namespace StudentsDistribution.Tests;

public class LocalizationTests
{
    // Same order as Program.cs: request localization, then the exception middleware
    private static async Task<(int Status, string Message)> Invoke(string? acceptLanguage, RequestDelegate next)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        if (acceptLanguage is not null)
            context.Request.Headers.AcceptLanguage = acceptLanguage;

        var exceptions = new ExceptionMiddleware(Logger.None);
        var localization = new RequestLocalizationMiddleware(ctx => exceptions.InvokeAsync(ctx, next),
            Options.Create(Messages.CreateRequestLocalizationOptions()), NullLoggerFactory.Instance);
        await localization.Invoke(context);

        context.Response.Body.Position = 0;
        var json = JsonDocument.Parse(context.Response.Body).RootElement;
        return (context.Response.StatusCode, json.GetProperty("message").GetString()!);
    }

    [Theory]
    [InlineData(null, "Room 101 already exists")]
    [InlineData("de", "Room 101 already exists")]
    [InlineData("en-US", "Room 101 already exists")]
    [InlineData("fr", "La salle 101 existe déjà")]
    [InlineData("fr-FR,fr;q=0.9", "La salle 101 existe déjà")]
    [InlineData("ar-LB", "القاعة 101 موجودة مسبقًا")]
    [InlineData("ar", "القاعة 101 موجودة مسبقًا")]
    public async Task DistributionException_message_follows_Accept_Language(string? acceptLanguage, string expected)
    {
        var (status, message) = await Invoke(acceptLanguage,
            _ => throw new DistributionException(Messages.Get("RoomAlreadyExists", 101)));

        Assert.Equal(StatusCodes.Status400BadRequest, status);
        Assert.Equal(expected, message);
    }

    [Theory]
    [InlineData(null, "An error occurred. Reload the page.")]
    [InlineData("fr", "Une erreur s'est produite. Rechargez la page.")]
    [InlineData("ar-LB", "حدث خطأ. أعد تحميل الصفحة.")]
    public async Task Unexpected_exception_generic_message_is_localized(string? acceptLanguage, string expected)
    {
        var (status, message) = await Invoke(acceptLanguage, _ => throw new InvalidOperationException("secret"));

        Assert.Equal(StatusCodes.Status500InternalServerError, status);
        Assert.Equal(expected, message);
    }

    [Fact]
    public async Task Service_exception_uses_current_UI_culture()
    {
        using var db = new TestDb();
        db.AddSubject("Physics", TestDb.Students("EN", 3, "s"));
        db.AddRooms((101, 2));

        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        await using (var context = db.NewContext())
        {
            var ex = await Assert.ThrowsAsync<DistributionException>(() => new RoomService(context).GetById(999, default));
            Assert.Equal("Salle introuvable", ex.Message);
        }

        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar-LB");
        await using (var context = db.NewContext())
        {
            var ex = await Assert.ThrowsAsync<NotEnoughCapacityExeption>(() => new DistributionService(context).DistributeAllAsync(default));
            Assert.Equal("عدد طلاب «Physics» يتجاوز السعة الإجمالية للقاعات. عدد المقاعد الناقصة: 1. أضف قاعات أو زد سعة القاعات.", ex.Message);
        }

        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        await using (var context = db.NewContext())
        {
            var ex = await Assert.ThrowsAsync<NotEnoughCapacityExeption>(() => new DistributionService(context).DistributeAllAsync(default));
            Assert.StartsWith("« Physics FR »", ex.Message);
        }
    }

    [Theory]
    [InlineData("en", "Math", "Maths", "Math")]
    [InlineData("ar-LB", "Math", "Maths", "Math")]
    [InlineData("fr", "Math", "Maths", "Maths")]
    [InlineData("fr", "Math", "", "Math")]
    [InlineData("en", "", "Maths", "Maths")]
    [InlineData("en", null, null, "")]
    public void SubjectName_follows_UI_culture_with_fallback(string culture, string? english, string? french, string expected)
    {
        // Synchronous test: restore the thread's culture so later tests aren't affected
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            Assert.Equal(expected, Messages.SubjectName(english, french));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Every_message_is_translated()
    {
        var resources = new System.Resources.ResourceManager(typeof(Messages));
        var english = resources.GetResourceSet(CultureInfo.InvariantCulture, true, false)!
            .Cast<System.Collections.DictionaryEntry>().Select(e => (string)e.Key).Order().ToList();

        foreach (var culture in new[] { "fr", "ar" })
        {
            var translated = resources.GetResourceSet(CultureInfo.GetCultureInfo(culture), true, false)!
                .Cast<System.Collections.DictionaryEntry>().Select(e => (string)e.Key).Order().ToList();
            Assert.Equal(english, translated);
        }
    }
}
