using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Domain;
using Oggio.Infrastructure.Images;
using Oggio.Infrastructure.Collections;
namespace Oggio.Cli;

/// <summary>
/// og restaurants: lists and shows the restaurants of one database (L2-378), and publishes, unpublishes, closes or removes
/// one (L2-379). Reading needs <c>oggio_restaurant_reader</c> in production and changing needs <c>oggio_restaurant_writer</c>.
/// </summary>
internal static class RestaurantCommands
{
    private sealed record Stored(Guid Id, string Slug, string Name, string Cuisine, string Area, int? PriceRange, string Status,
        string Summary, string Address, string Website, string Phone, string BookingLink, string Hours, string UpdatedBy, int Photos, bool Cover, int NoAlt = 0)
    {
        public string Description { get; init; } = "";
        public double? Latitude { get; init; }
        public double? Longitude { get; init; }
        public string TimeZone { get; init; } = "America/Toronto";
        public string FamilyDetails { get; init; } = "[]";
        public string DietaryOptions { get; init; } = "[]";
        public long UpdatedTicks { get; init; }
        public Picture[] Pictures { get; init; } = [];
    }

    private sealed record Picture(string Id, string Alt, bool Cover, string Origin);

    internal static string Probe(bool production) => production
        ? "SELECT TOP 0 Id, Slug, Status, Hours FROM dbo.Restaurants; SELECT TOP 0 Slug FROM dbo.RestaurantSlugs; SELECT TOP 0 IsCover FROM dbo.RestaurantPhotos"
        : "SELECT Id, Slug, Status, Hours FROM Restaurants LIMIT 0; SELECT Slug FROM RestaurantSlugs LIMIT 0; SELECT IsCover FROM RestaurantPhotos LIMIT 0";

    public static int Run(CommandDefinition command, Dictionary<string, string> given, TextWriter output, TextWriter error,
        CliEnvironment environment)
    {
        var verb = command.Name["restaurants ".Length..];
        int Usage(string message)
        {
            error.WriteLine(message);
            error.WriteLine("Run og --help for commands and examples.");
            return ExitCodes.Usage;
        }

        // Every flag is settled before anything reads configuration or opens a database.
        var production = given.ContainsKey("--production");
        if (production == given.ContainsKey("--local")) return Usage("Choose exactly one of --local or --production.");
        var json = given.ContainsKey("--json");
        string? Flag(string name) => given.GetValueOrDefault(name)?.Trim();
        if (given.ContainsKey("--status") && Flag("--status") is not ("draft" or "published" or "closed"))
            return Usage("--status is draft, published or closed.");
        foreach (var name in new[] { "--area", "--cuisine", "--restaurant" })
            if (given.ContainsKey(name) && Flag(name) is { Length: 0 }) return Usage($"{name} needs a value.");

        if (verb == "images generate") return GenerateImages(production, given, Usage, output, error, environment);
        if (verb is "images set" or "images remove") return Images(verb, production, given, Usage, output, error, environment);
        if (verb == "update") return Update(production, given, Usage, output, error, environment);
        if (verb == "create") return Create(production, given, Usage, output, error, environment);
        if (verb is "publish" or "unpublish" or "close" or "remove") return Change(verb, production, given, Usage, output, error, environment);

        var report = new TransferReport("restaurants " + verb, production ? "production" : "local", json, output, error, environment);
        if (verb == "export" && given["--output"].Trim().Length == 0) return Usage("--output needs a file name.");
        Target target;
        try { target = TargetResolver.Open(production, false, environment, error, Probe(production)); }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was read.");
        }
        using (target.Connection)
        {
            try
            {
                var all = Read(target);
                if (verb == "export")
                {
                    // A sign-in from before the tag grants cannot read tags. The file then has no `tags`, which an update
                    // leaves alone, so the export still works until infra/setup.ps1 -PermissionsOnly has run.
                    List<TagCommands.Tag>? tags = null;
                    try { tags = TagCommands.Read(target); }
                    catch (DbException) { error.WriteLine("Tags were left out of the file: this sign-in cannot read them."); }
                    return Export(all, tags, given["--output"], report, error);
                }
                if (verb == "list")
                {
                    var shown = all.Where(x => Flag("--area") is not { } area || Same(x.Area, area))
                        .Where(x => Flag("--cuisine") is not { } cuisine || Same(x.Cuisine, cuisine))
                        .Where(x => Flag("--status") is not { } status || x.Status == status)
                        .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray();
                    if (!json) foreach (var x in shown)
                        output.WriteLine(string.Join("  ", x.Slug, x.Name, x.Status, x.Cuisine, x.Area, Price(x.PriceRange),
                            x.Photos == 0 ? "no photo" : Count(x.Photos, "photo", "photos")));
                    return report.Finish("completed", ExitCodes.Success,
                        new { restaurants = new JsonArray([.. shown.Select(x => (JsonNode?)Summary(x))]) },
                        shown.Length == 0 ? "No restaurants." : Count(shown.Length, "restaurant", "restaurants") + ".");
                }
                var slug = Flag("--restaurant")!;
                var found = all.FirstOrDefault(x => x.Slug == slug) ?? FromOldLink(target, all, slug);
                if (found == null)
                {
                    error.WriteLine("No restaurant has that link. Copy it from Oggio Admin › Restaurants.");
                    return report.Finish("invalid", ExitCodes.Usage, new { }, "Nothing was read.");
                }
                if (!json) Show(found, output);
                return report.Finish("completed", ExitCodes.Success, new { restaurant = Detail(found) }, "1 restaurant.");
            }
            catch (OperationCanceledException) { error.WriteLine("Cancelled."); }
            catch (DbException) { error.WriteLine("og could not read the restaurants. Check that your role is oggio_restaurant_reader."); }
            // A stack trace could quote stored values.
            catch (Exception) { error.WriteLine("og could not complete the command."); }
            return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was read.");
        }
    }

    private const string Actor = "og";
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web) { UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow };

    /// <summary>L2-380: create one draft from a file that holds its details, and publish it with --publish.</summary>
    private static int Create(bool production, Dictionary<string, string> given, Func<string, int> usage, TextWriter output, TextWriter error,
        CliEnvironment environment)
    {
        var json = given.ContainsKey("--json");
        var preview = given.ContainsKey("--dry-run");
        if (preview && given.ContainsKey("--confirm")) return usage("Use --dry-run or --confirm, not both.");
        var publish = given.ContainsKey("--publish");
        RestaurantDetails? details;
        var path = given["--input"];
        try { details = JsonSerializer.Deserialize<RestaurantDetails>(File.ReadAllText(path), Web); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return usage($"og could not read a restaurant from {Path.GetFileName(path)}. It holds one JSON object with the restaurant's details.");
        }
        if (details is null) return usage("The file holds no restaurant.");
        var problems = RestaurantRules.Problems(details);
        if (publish) problems.AddRange(RestaurantRules.Missing(details).Select(x => $"It cannot be published without its {x}."));
        if (problems.Count > 0)
        {
            foreach (var problem in problems) error.WriteLine(problem);
            return usage("Nothing was created.");
        }
        var slug = string.IsNullOrWhiteSpace(details.Slug) ? RestaurantRules.Slugify(details.Name!) : details.Slug;
        if (slug.Length == 0) return usage("The name needs letters or digits to make a link from.");
        var report = new TransferReport("restaurants create", production ? "production" : "local", json, output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the change first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        Target target;
        try { target = TargetResolver.Open(production, !preview, environment, error, Probe(production)); }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            try
            {
                if (!preview && (!CollectionEditStore.May(target.Connection, production, "dbo.CreateRestaurant") ||
                    publish && !CollectionEditStore.May(target.Connection, production, "dbo.SetRestaurantStatus")))
                {
                    error.WriteLine("Your sign-in cannot change restaurants. Ask an owner to add you to oggio_restaurant_writer.");
                    return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
                }
                var all = Read(target);
                var same = all.FirstOrDefault(x => x.Slug == slug) ?? FromOldLink(target, all, slug);
                if (same is not null)
                {
                    // Running it again changes nothing. Another restaurant with that link is a conflict.
                    if (Same(same.Name, details.Name!) && Same(same.Address, details.Address ?? ""))
                        return report.Finish("unchanged", ExitCodes.Success, new { restaurant = same.Slug }, $"{same.Name} already exists.");
                    error.WriteLine("Another restaurant has used the link " + slug + ". Give this one a different \"slug\".");
                    return report.Finish("invalid", ExitCodes.Usage, new { }, "Nothing was changed.");
                }
                var words = $"create {details.Name!.Trim()} at oggio.ca/restaurants/{slug} as a {(publish ? "published restaurant" : "draft")}";
                if (preview) return report.Finish("dry-run", ExitCodes.Success, new { restaurant = slug, would = "create", publish }, "Would " + words + ".");
                var ticks = environment.Clock.GetUtcNow().UtcTicks;
                var id = Guid.NewGuid();
                if (!Insert(target, id, slug, details, ticks))
                {
                    error.WriteLine("Another restaurant has used that link. Run the command again.");
                    return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was changed.");
                }
                if (publish && !Apply(target, "publish", new(id, slug, details.Name!.Trim(), "", "", null, "draft", "", "", "", "", "", "[]", "", 0, false), "published", ticks))
                {
                    error.WriteLine("It was created as a draft, but the database refused to publish it. Check it in Oggio Admin.");
                    return report.Finish("failed", ExitCodes.Failed, new { restaurant = slug }, "Created as a draft only.");
                }
                return report.Finish("completed", ExitCodes.Success, new { restaurant = slug, status = publish ? "published" : "draft" },
                    $"Created {details.Name!.Trim()} as {(publish ? "published" : "a draft")}.");
            }
            catch (OperationCanceledException) { error.WriteLine("Cancelled."); }
            catch (DbException) { error.WriteLine("og could not create the restaurant. Check it with og restaurants list."); }
            catch (Exception) { error.WriteLine("og could not complete the command."); }
            return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was changed.");
        }
    }

    // What an export holds for one restaurant. An update reads every field but id, version and status.
    private static JsonObject Entry(Stored x)
    {
        var d = Details(x);
        return new()
        {
            ["id"] = x.Id, ["version"] = x.UpdatedTicks, ["status"] = x.Status, ["slug"] = x.Slug, ["name"] = d.Name, ["cuisine"] = d.Cuisine,
            ["summary"] = d.Summary, ["description"] = d.Description, ["address"] = d.Address, ["latitude"] = d.Latitude, ["longitude"] = d.Longitude,
            ["area"] = d.Area, ["timeZone"] = d.TimeZone, ["priceRange"] = d.PriceRange, ["website"] = d.Website, ["phone"] = d.Phone,
            ["bookingLink"] = d.BookingLink, ["familyDetails"] = JsonSerializer.SerializeToNode(d.FamilyDetails, Web),
            ["dietaryOptions"] = JsonSerializer.SerializeToNode(d.DietaryOptions, Web), ["hours"] = JsonSerializer.SerializeToNode(d.Hours, Web)
        };
    }

    private static RestaurantDetails Details(Stored x) => new(x.Name, x.Slug, x.Cuisine, x.Summary, x.Description, x.Address, x.Latitude, x.Longitude,
        x.Area, x.TimeZone, x.PriceRange, x.Website, x.Phone, x.BookingLink, JsonSerializer.Deserialize<string[]>(x.FamilyDetails, Web) ?? [],
        JsonSerializer.Deserialize<string[]>(x.DietaryOptions, Web) ?? [], JsonSerializer.Deserialize<OpeningPeriod[]>(x.Hours, Web) ?? []);

    // Trimmed and defaulted as a save would store it, so that a file that says what is stored changes nothing.
    private static string Normal(RestaurantDetails d)
    {
        static string T(string? s) => s?.Trim() ?? "";
        return JsonSerializer.Serialize(new object?[] { T(d.Name), T(d.Cuisine), T(d.Summary), T(d.Description), T(d.Address), d.Latitude, d.Longitude,
            T(d.Area), string.IsNullOrWhiteSpace(d.TimeZone) ? "America/Toronto" : d.TimeZone, d.PriceRange, T(d.Website), T(d.Phone), T(d.BookingLink),
            d.FamilyDetails ?? [], d.DietaryOptions ?? [], d.Hours ?? [] }, Web);
    }

    private static int Export(Stored[] all, List<TagCommands.Tag>? tags, string path, TransferReport report, TextWriter error)
    {
        try
        {
            using var file = new OutputFile(path);
            using (var writer = new Utf8JsonWriter(file.Stream, new JsonWriterOptions { Indented = true }))
                new JsonObject
                {
                    ["restaurants"] = new JsonArray([.. all.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Select(x =>
                    {
                        var entry = Entry(x);
                        // Staff's tags travel with the restaurant (L2-397 criterion 5).
                        if (tags != null)
                            entry["tags"] = new JsonArray([.. TagCommands.Of(tags, TagRules.Restaurant, x.Id.ToString("D")).Select(tag => (JsonNode?)tag)]);
                        return (JsonNode?)entry;
                    })])
                }.WriteTo(writer);
            file.Publish();
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error.WriteLine("The output file could not be created. An existing file is never replaced.");
            return report.Finish("failed", ExitCodes.Failed, new { restaurants = 0 }, "Export failed.");
        }
        return report.Finish("completed", ExitCodes.Success, new { restaurants = all.Length }, Count(all.Length, "restaurant", "restaurants") + " written.");
    }

    /// <summary>L2-382: add one photo from a file, or remove one. The file passes the rules of every other photo (L2-346, L2-377).</summary>
    private static int Images(string verb, bool production, Dictionary<string, string> given, Func<string, int> usage, TextWriter output,
        TextWriter error, CliEnvironment environment)
    {
        var json = given.ContainsKey("--json");
        var preview = given.ContainsKey("--dry-run");
        if (preview && given.ContainsKey("--confirm")) return usage("Use --dry-run or --confirm, not both.");
        var slug = given["--restaurant"].Trim();
        if (slug.Length == 0) return usage("--restaurant needs the restaurant's link.");
        var adding = verb == "images set";
        EncodedPhoto? photo = null;
        string alt = "";
        Guid image = default;
        if (adding)
        {
            alt = given["--alt"].Trim();
            if (alt.Length is 0 or > 300) return usage("--alt describes the photo in 1 to 300 characters.");
            try
            {
                var original = File.ReadAllBytes(given["--file"]);
                photo = PhotoEncoder.Encode(original, PhotoEncoder.UploadWidth);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return usage(e is ArgumentException ? e.Message : "og could not read that file.");
            }
        }
        else if (!Guid.TryParseExact(given["--image"].Trim(), "N", out image)) return usage("--image is a photo's ID from og restaurants show.");
        var report = new TransferReport("restaurants " + verb, production ? "production" : "local", json, output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the change first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        var procedure = adding ? "dbo.AddRestaurantPhoto" : "dbo.RemoveRestaurantPhoto";
        Target target;
        try { target = TargetResolver.Open(production, !preview, environment, error, Probe(production)); }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            try
            {
                if (!preview && !CollectionEditStore.May(target.Connection, production, procedure))
                {
                    error.WriteLine("Your sign-in cannot change restaurants. Ask an owner to add you to oggio_restaurant_writer.");
                    return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
                }
                var all = Read(target);
                var found = all.FirstOrDefault(x => x.Slug == slug) ?? FromOldLink(target, all, slug);
                if (found == null)
                {
                    error.WriteLine("No restaurant has that link. Copy it from Oggio Admin › Restaurants.");
                    return report.Finish("invalid", ExitCodes.Usage, new { }, "Nothing was changed.");
                }
                if (!adding && found.Pictures.All(p => p.Id != image.ToString("N")))
                {
                    error.WriteLine("That restaurant has no photo with that ID. og restaurants show lists them.");
                    return report.Finish("invalid", ExitCodes.Usage, new { }, "Nothing was changed.");
                }
                var cover = given.ContainsKey("--cover") || found.Pictures.Length == 0;
                var words = adding ? $"add a photo to {found.Name}{(cover ? " as its cover" : "")}" : $"remove that photo from {found.Name}";
                if (preview) return report.Finish("dry-run", ExitCodes.Success, new { restaurant = found.Slug, would = verb }, "Would " + words + ".");
                var newId = Guid.NewGuid();
                var changed = ChangePhoto(target, found, adding ? newId : image, photo, alt, cover, environment.Clock.GetUtcNow().UtcTicks);
                if (changed == 2)
                    return report.Finish("completed", ExitCodes.Success, new { restaurant = found.Slug, already = true }, $"{found.Name} already has that photo. Nothing was changed.");
                if (changed != 1)
                {
                    error.WriteLine("The restaurant changed or went away while og ran. Run the command again.");
                    return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was changed.");
                }
                return report.Finish("completed", ExitCodes.Success, adding ? new { restaurant = found.Slug, image = newId.ToString("N"), cover } : new { restaurant = found.Slug, removed = image.ToString("N") },
                    adding ? $"Added a photo to {found.Name}. Its ID is {newId:N}." : $"Removed the photo from {found.Name}.");
            }
            catch (OperationCanceledException) { error.WriteLine("Cancelled."); }
            catch (DbException) { error.WriteLine("og could not change the photos. Nothing was changed that og can name; check it with og restaurants show."); }
            catch (Exception) { error.WriteLine("og could not complete the command."); }
            return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was changed.");
        }
    }

    /// <summary>L2-382 criterion 7: a Nano Banana photo for each restaurant that has none, or for the one named, labelled Illustration to families.</summary>
    private static int GenerateImages(bool production, Dictionary<string, string> given, Func<string, int> usage, TextWriter output,
        TextWriter error, CliEnvironment environment)
    {
        var preview = given.ContainsKey("--dry-run");
        if (preview && given.ContainsKey("--confirm")) return usage("Use --dry-run or --confirm, not both.");
        var only = given.GetValueOrDefault("--restaurant")?.Trim();
        var missingOnly = given.ContainsKey("--missing-only");
        if (only is null == !missingOnly) return usage("Choose --restaurant <link> or --missing-only.");
        var limit = int.MaxValue;
        if (given.ContainsKey("--limit") && (!int.TryParse(given["--limit"], out limit) || limit < 1)) return usage("--limit is a number of 1 or more.");
        var report = new TransferReport("restaurants images generate", production ? "production" : "local", given.ContainsKey("--json"), output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the prompts and the cost first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        var key = environment.Configuration(NanoBanana.KeyName);
        if (!preview && string.IsNullOrWhiteSpace(key))
        {
            error.WriteLine($"Generating needs a Nano Banana (Gemini) API key. Create one at aistudio.google.com and set {NanoBanana.KeyName}.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        Target target;
        try { target = TargetResolver.Open(production, !preview, environment, error, Probe(production)); }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            var added = 0;
            try
            {
                if (!preview && production && !CollectionEditStore.May(target.Connection, production, "dbo.AddGeneratedRestaurantPhoto"))
                {
                    error.WriteLine("Your sign-in cannot change restaurants. Ask an owner to add you to oggio_restaurant_writer.");
                    return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
                }
                var all = Read(target);
                var chosen = (only is null ? all.Where(x => x.Photos == 0) : all.Where(x => x.Slug == only)).Take(limit).ToArray();
                if (only is not null && chosen.Length == 0)
                {
                    error.WriteLine("No restaurant has that link. Copy it from Oggio Admin › Restaurants.");
                    return report.Finish("invalid", ExitCodes.Usage, new { }, "Nothing was changed.");
                }
                foreach (var item in chosen)
                {
                    var prompt = NanoBanana.RestaurantPrompt(item.Name, item.Cuisine, item.Area);
                    report.Progress($"{item.Slug}  {(preview ? "would generate" : "generating")}  prompt: {prompt}");
                    if (preview) continue;
                    using var http = environment.Http();
                    var made = new NanoBanana(http, key!).Generate(prompt, environment.Cancel).GetAwaiter().GetResult();
                    var photo = PhotoEncoder.Encode(made.Bytes, PhotoEncoder.WebWidth);
                    var alt = made.Alt ?? $"Illustration for {item.Name}";
                    if (alt.Length > 300) alt = alt[..299].TrimEnd() + "…";
                    var photoId = Guid.NewGuid();
                    if (!AddGenerated(target, item, photoId, photo, alt, prompt, environment.Clock.GetUtcNow().UtcTicks))
                    {
                        error.WriteLine("The restaurant changed or went away while og ran. Run the command again.");
                        return report.Finish("failed", ExitCodes.Failed, new { added }, added == 0 ? "Nothing was changed." : $"{added} generated before it stopped.");
                    }
                    added++;
                }
                return report.Finish("completed", ExitCodes.Success, new { restaurants = chosen.Length, added },
                    preview ? $"{chosen.Length} to generate, about ${chosen.Length * NanoBanana.PricePerImage:0.00} at ${NanoBanana.PricePerImage} each. Preview only. Nothing was changed."
                        : $"{added} generated.");
            }
            catch (OperationCanceledException) { error.WriteLine("Cancelled."); }
            catch (GenerationRefusedException refused) { error.WriteLine(refused.Message); }
            catch (Exception e) when (e is IOException or ArgumentException) { error.WriteLine(e.Message); }
            catch (DbException) { error.WriteLine("og could not save the photo. Check it with og restaurants show."); }
            catch (Exception) { error.WriteLine("og could not complete the command."); }
            return report.Finish("failed", ExitCodes.Failed, new { added }, added == 0 ? "Nothing was changed." : $"{added} generated before it stopped.");
        }
    }

    private static bool AddGenerated(Target target, Stored found, Guid photoId, EncodedPhoto photo, string alt, string prompt, long ticks)
    {
        using var transaction = target.Connection.BeginTransaction();
        using var command = target.Connection.CreateCommand();
        command.Transaction = transaction;
        object Id(Guid id) => target.Production ? id : id.ToString().ToUpperInvariant();
        Add(command, "@RestaurantId", Id(found.Id));
        Add(command, "@PhotoId", Id(photoId));
        Add(command, "@Bytes", photo.Bytes);
        Add(command, "@ContentType", photo.ContentType);
        Add(command, "@Alt", alt);
        Add(command, "@Model", NanoBanana.Model);
        Add(command, "@Prompt", prompt);
        Add(command, "@UpdatedTicks", ticks);
        Add(command, "@UpdatedBy", Actor);
        if (target.Production)
        {
            command.CommandType = System.Data.CommandType.StoredProcedure;
            command.CommandText = "dbo.AddGeneratedRestaurantPhoto";
            var done = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
            if (done) transaction.Commit();
            return done;
        }
        command.CommandText =
            "INSERT INTO AdminPhotos (Id, Bytes, ContentType) VALUES (@PhotoId, @Bytes, @ContentType); " +
            "INSERT INTO RestaurantPhotos (Id, RestaurantId, Position, IsCover, Alt, Origin, Model, Prompt) " +
            "SELECT @PhotoId, @RestaurantId, COALESCE(MAX(Position), -1) + 1, CASE WHEN COUNT(*) = 0 THEN 1 ELSE 0 END, @Alt, 'generated', @Model, @Prompt FROM RestaurantPhotos WHERE RestaurantId = @RestaurantId; " +
            "UPDATE Restaurants SET UpdatedTicks = @UpdatedTicks, UpdatedBy = @UpdatedBy WHERE Id = @RestaurantId";
        command.ExecuteNonQuery();
        transaction.Commit();
        return true;
    }

    /// <summary>1 when it changed, 0 when the restaurant moved on, 2 when the restaurant already holds this picture.</summary>
    private static int ChangePhoto(Target target, Stored found, Guid photoId, EncodedPhoto? photo, string alt, bool cover, long ticks)
    {
        using var transaction = target.Connection.BeginTransaction();
        using var command = target.Connection.CreateCommand();
        command.Transaction = transaction;
        var adding = photo != null;
        object Id(Guid id) => target.Production ? id : id.ToString().ToUpperInvariant();
        Add(command, "@RestaurantId", Id(found.Id));
        Add(command, "@PhotoId", Id(photoId));
        Add(command, "@UpdatedTicks", ticks);
        Add(command, "@UpdatedBy", Actor);
        if (adding)
        {
            Add(command, "@Bytes", photo!.Bytes);
            Add(command, "@ContentType", photo.ContentType);
            Add(command, "@Alt", alt);
            Add(command, "@Cover", cover);
        }
        if (target.Production)
        {
            command.CommandType = System.Data.CommandType.StoredProcedure;
            command.CommandText = adding ? "dbo.AddRestaurantPhoto" : "dbo.RemoveRestaurantPhoto";
            var done = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
            if (done == 1) transaction.Commit();
            return done;
        }
        if (adding)
        {
            using var same = target.Connection.CreateCommand();
            same.Transaction = transaction;
            same.CommandText = "SELECT 1 FROM RestaurantPhotos r JOIN AdminPhotos a ON a.Id = r.Id WHERE r.RestaurantId = @RestaurantId AND a.Bytes = @Bytes LIMIT 1";
            Add(same, "@RestaurantId", Id(found.Id));
            Add(same, "@Bytes", photo!.Bytes);
            if (same.ExecuteScalar() is not null) return 2;
            command.CommandText =
                "INSERT INTO AdminPhotos (Id, Bytes, ContentType) VALUES (@PhotoId, @Bytes, @ContentType); " +
                (cover ? "UPDATE RestaurantPhotos SET IsCover = 0 WHERE RestaurantId = @RestaurantId; " : "") +
                "INSERT INTO RestaurantPhotos (Id, RestaurantId, Position, IsCover, Alt, Origin, Model, Prompt) " +
                "SELECT @PhotoId, @RestaurantId, COALESCE(MAX(Position), -1) + 1, @Cover, @Alt, 'upload', '', '' FROM RestaurantPhotos WHERE RestaurantId = @RestaurantId; " +
                "UPDATE Restaurants SET UpdatedTicks = @UpdatedTicks, UpdatedBy = @UpdatedBy WHERE Id = @RestaurantId";
        }
        else
        {
            // The cover passes to the next photo, so a restaurant with photos always has one.
            command.CommandText =
                "DELETE FROM RestaurantPhotos WHERE Id = @PhotoId AND RestaurantId = @RestaurantId; " +
                "UPDATE RestaurantPhotos SET IsCover = 1 WHERE Id = (SELECT Id FROM RestaurantPhotos WHERE RestaurantId = @RestaurantId ORDER BY Position LIMIT 1) " +
                "AND NOT EXISTS (SELECT 1 FROM RestaurantPhotos WHERE RestaurantId = @RestaurantId AND IsCover = 1); " +
                "UPDATE Restaurants SET UpdatedTicks = @UpdatedTicks, UpdatedBy = @UpdatedBy WHERE Id = @RestaurantId";
        }
        command.ExecuteNonQuery();
        transaction.Commit();
        return 1;
    }

    private sealed record Edit(Stored Was, RestaurantDetails Now);

    /// <summary>L2-381: save what an edited export says. A copy that is out of date is refused whole, and nothing changes.</summary>
    private static int Update(bool production, Dictionary<string, string> given, Func<string, int> usage, TextWriter output, TextWriter error,
        CliEnvironment environment)
    {
        var json = given.ContainsKey("--json");
        var preview = given.ContainsKey("--dry-run");
        if (preview && given.ContainsKey("--confirm")) return usage("Use --dry-run or --confirm, not both.");
        var path = given["--input"];
        var entries = new List<(Guid Id, long Version, RestaurantDetails Details)>();
        // The tags each entry names. An entry without `tags` leaves that restaurant's tags alone (L2-397 criterion 5).
        var wanted = new Dictionary<Guid, string[]>();
        var problems = new List<string>();
        try
        {
            var document = JsonNode.Parse(File.ReadAllText(path))?.AsObject() ?? throw new JsonException();
            foreach (var node in document["restaurants"]!.AsArray())
            {
                var entry = node!.AsObject();
                var id = (Guid)entry["id"]!;
                var version = (long)entry["version"]!;
                entry.Remove("id");
                entry.Remove("version");
                entry.Remove("status");
                var named = entry["tags"]?.AsArray().Select(x => TagRules.Clean((string)x!)).ToArray();
                entry.Remove("tags");
                var details = entry.Deserialize<RestaurantDetails>(Web) ?? throw new JsonException();
                var label = details.Slug ?? details.Name ?? id.ToString();
                if (named != null)
                {
                    problems.AddRange(named.Select(TagRules.Problem).OfType<string>().Distinct().Select(x => label + ": " + x));
                    wanted[id] = [.. named.DistinctBy(TagRules.Key)];
                }
                problems.AddRange(RestaurantRules.Problems(details).Select(x => label + ": " + x));
                if (string.IsNullOrWhiteSpace(details.Slug)) problems.Add(label + ": the file must keep the restaurant's slug.");
                if (entries.Any(x => x.Id == id)) problems.Add(label + ": the file names this restaurant twice.");
                entries.Add((id, version, details));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or InvalidOperationException
            or FormatException or NullReferenceException)
        {
            return usage($"og could not read restaurants from {Path.GetFileName(path)}. Use a file that og restaurants export wrote.");
        }
        if (problems.Count > 0)
        {
            foreach (var problem in problems) error.WriteLine(problem);
            return usage("Nothing was changed.");
        }
        var report = new TransferReport("restaurants update", production ? "production" : "local", json, output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the changes first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        Target target;
        try { target = TargetResolver.Open(production, !preview, environment, error, Probe(production)); }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            try
            {
                if (!preview && !(CollectionEditStore.May(target.Connection, production, "dbo.UpdateRestaurant") &&
                        (wanted.Count == 0 || CollectionEditStore.May(target.Connection, production, "dbo.SetItemTags"))))
                {
                    error.WriteLine("Your sign-in cannot change restaurants or their tags. Ask an owner to add you to oggio_restaurant_writer.");
                    return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
                }
                var all = Read(target);
                var edits = new List<Edit>();
                var stale = new List<string>();
                foreach (var (id, version, details) in entries)
                {
                    var was = all.FirstOrDefault(x => Key(x.Id) == Key(id));
                    if (was is null) stale.Add(details.Slug + ": no restaurant has this ID any more.");
                    else if (was.UpdatedTicks != version) stale.Add(details.Slug + ": it changed after you exported it. Export again and redo your edit.");
                    else if (was.Slug != details.Slug) stale.Add(details.Slug + ": a link cannot change here. Rename it in Oggio Admin.");
                    else if (Normal(Details(was)) != Normal(details)) edits.Add(new(was, details));
                }
                if (stale.Count > 0)
                {
                    foreach (var line in stale) error.WriteLine(line);
                    return report.Finish("invalid", ExitCodes.Usage, new { stale = stale.Count }, "Nothing was changed. A stale copy is never saved over newer work.");
                }
                var retags = new List<(string Slug, string Item, string[] Add, string[] Remove)>();
                if (wanted.Count > 0)
                {
                    var tags = TagCommands.Read(target);
                    foreach (var (id, named) in wanted)
                    {
                        var was = all.First(x => Key(x.Id) == Key(id));
                        var (add, remove) = TagCommands.Plan(tags, TagRules.Restaurant, was.Id.ToString("D"), named);
                        if (add.Length + remove.Length > 0) retags.Add((was.Slug, was.Id.ToString("D"), add, remove));
                    }
                }
                foreach (var edit in edits) report.Progress($"{(preview ? "would change" : "changing")} {edit.Was.Slug}");
                foreach (var retag in retags) report.Progress($"{(preview ? "would change" : "changing")} the tags of {retag.Slug}");
                var touched = edits.Select(edit => edit.Was.Slug).Concat(retags.Select(retag => retag.Slug)).Distinct().Count();
                var counts = new { changed = touched, unchanged = entries.Count - touched };
                if (preview || touched == 0)
                    return report.Finish(preview ? "dry-run" : "unchanged", ExitCodes.Success, counts,
                        touched == 0 ? "Nothing differs from the database." : $"Would change {Count(touched, "restaurant", "restaurants")}.");
                if (!Save(target, edits, retags, environment.Clock.GetUtcNow().UtcTicks))
                {
                    error.WriteLine("A restaurant changed while og ran. Export again and redo your edit. Nothing was changed.");
                    return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was changed.");
                }
                return report.Finish("completed", ExitCodes.Success, counts, $"Changed {Count(touched, "restaurant", "restaurants")}.");
            }
            catch (OperationCanceledException) { error.WriteLine("Cancelled."); }
            catch (DbException) { error.WriteLine("og could not change the restaurants. Nothing was changed."); }
            catch (Exception) { error.WriteLine("og could not complete the command."); }
            return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was changed.");
        }
    }

    // All or none: each change must still find the version the export held.
    private static bool Save(Target target, List<Edit> edits, List<(string Slug, string Item, string[] Add, string[] Remove)> retags, long ticks)
    {
        using var transaction = target.Connection.BeginTransaction();
        foreach (var (was, d) in edits)
        {
            using var command = target.Connection.CreateCommand();
            command.Transaction = transaction;
            object Or(object? value) => value ?? DBNull.Value;
            string Text(string? value) => value?.Trim() ?? "";
            var values = new (string Name, object Value)[]
            {
                ("@Id", target.Production ? was.Id : was.Id.ToString().ToUpperInvariant()), ("@Expected", was.UpdatedTicks), ("@Name", d.Name!.Trim()),
                ("@Cuisine", Text(d.Cuisine)), ("@Summary", Text(d.Summary)), ("@Description", Text(d.Description)), ("@Address", Text(d.Address)),
                ("@Latitude", Or(d.Latitude)), ("@Longitude", Or(d.Longitude)), ("@Area", Text(d.Area)),
                ("@TimeZone", string.IsNullOrWhiteSpace(d.TimeZone) ? "America/Toronto" : d.TimeZone), ("@PriceRange", Or(d.PriceRange)),
                ("@Website", Text(d.Website)), ("@Phone", Text(d.Phone)), ("@BookingLink", Text(d.BookingLink)),
                ("@FamilyDetails", JsonSerializer.Serialize(d.FamilyDetails ?? [], Web)), ("@DietaryOptions", JsonSerializer.Serialize(d.DietaryOptions ?? [], Web)),
                ("@Hours", JsonSerializer.Serialize(d.Hours ?? [], Web)), ("@UpdatedTicks", ticks), ("@UpdatedBy", Actor)
            };
            foreach (var (name, value) in values) Add(command, name, value);
            int rows;
            if (target.Production)
            {
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.CommandText = "dbo.UpdateRestaurant";
                rows = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
            else
            {
                command.CommandText = "UPDATE Restaurants SET Name = @Name, Cuisine = @Cuisine, Summary = @Summary, Description = @Description, Address = @Address, " +
                    "Latitude = @Latitude, Longitude = @Longitude, Area = @Area, TimeZone = @TimeZone, PriceRange = @PriceRange, Website = @Website, Phone = @Phone, " +
                    "BookingLink = @BookingLink, FamilyDetails = @FamilyDetails, DietaryOptions = @DietaryOptions, Hours = @Hours, UpdatedTicks = @UpdatedTicks, " +
                    "UpdatedBy = @UpdatedBy WHERE Id = @Id AND UpdatedTicks = @Expected";
                rows = command.ExecuteNonQuery();
            }
            if (rows != 1)
            {
                transaction.Rollback();
                return false;
            }
        }
        foreach (var retag in retags) TagCommands.Set(target, transaction, TagRules.Restaurant, retag.Item, retag.Add, retag.Remove, ticks);
        transaction.Commit();
        return true;
    }

    private static bool Insert(Target target, Guid id, string slug, RestaurantDetails d, long ticks)
    {
        using var transaction = target.Connection.BeginTransaction();
        using var command = target.Connection.CreateCommand();
        command.Transaction = transaction;
        object Or(object? value) => value ?? DBNull.Value;
        string Text(string? value) => value?.Trim() ?? "";
        var values = new (string Name, object Value)[]
        {
            ("@Id", target.Production ? id : id.ToString().ToUpperInvariant()), ("@Slug", slug), ("@Name", d.Name!.Trim()), ("@Cuisine", Text(d.Cuisine)),
            ("@Summary", Text(d.Summary)), ("@Description", Text(d.Description)), ("@Address", Text(d.Address)), ("@Latitude", Or(d.Latitude)),
            ("@Longitude", Or(d.Longitude)), ("@Area", Text(d.Area)), ("@TimeZone", string.IsNullOrWhiteSpace(d.TimeZone) ? "America/Toronto" : d.TimeZone),
            ("@PriceRange", Or(d.PriceRange)), ("@Website", Text(d.Website)), ("@Phone", Text(d.Phone)), ("@BookingLink", Text(d.BookingLink)),
            ("@FamilyDetails", JsonSerializer.Serialize(d.FamilyDetails ?? [], Web)), ("@DietaryOptions", JsonSerializer.Serialize(d.DietaryOptions ?? [], Web)),
            ("@Hours", JsonSerializer.Serialize(d.Hours ?? [], Web)), ("@UpdatedTicks", ticks), ("@UpdatedBy", Actor)
        };
        foreach (var (name, value) in values) Add(command, name, value);
        if (target.Production)
        {
            command.CommandType = System.Data.CommandType.StoredProcedure;
            command.CommandText = "dbo.CreateRestaurant";
            var made = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
            if (made) transaction.Commit();
            return made;
        }
        command.CommandText = "INSERT INTO Restaurants (Id, Slug, Name, Cuisine, Summary, Description, Address, Latitude, Longitude, Area, TimeZone, PriceRange, Website, Phone, BookingLink, Status, FamilyDetails, DietaryOptions, Hours, UpdatedTicks, UpdatedBy) " +
            "VALUES (@Id, @Slug, @Name, @Cuisine, @Summary, @Description, @Address, @Latitude, @Longitude, @Area, @TimeZone, @PriceRange, @Website, @Phone, @BookingLink, 'draft', @FamilyDetails, @DietaryOptions, @Hours, @UpdatedTicks, @UpdatedBy); " +
            "INSERT INTO RestaurantSlugs (Slug, RestaurantId) VALUES (@Slug, @Id)";
        command.ExecuteNonQuery();
        transaction.Commit();
        return true;
    }
    private static readonly Dictionary<string, string> Statuses = new() { ["publish"] = "published", ["unpublish"] = "draft", ["close"] = "closed" };

    /// <summary>L2-379: publish, unpublish, close or remove one restaurant. Production goes through two procedures alone.</summary>
    private static int Change(string verb, bool production, Dictionary<string, string> given, Func<string, int> usage, TextWriter output,
        TextWriter error, CliEnvironment environment)
    {
        var json = given.ContainsKey("--json");
        var preview = given.ContainsKey("--dry-run");
        if (preview && given.ContainsKey("--confirm")) return usage("Use --dry-run or --confirm, not both.");
        var slug = given["--restaurant"].Trim();
        if (slug.Length == 0) return usage("--restaurant needs the restaurant's link.");
        var report = new TransferReport("restaurants " + verb, production ? "production" : "local", json, output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the change first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        var procedure = verb == "remove" ? "dbo.RemoveRestaurant" : "dbo.SetRestaurantStatus";
        Target target;
        try { target = TargetResolver.Open(production, !preview, environment, error, Probe(production)); }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            try
            {
                // The role is checked before anything is read in detail or changed.
                if (!preview && !CollectionEditStore.May(target.Connection, production, procedure))
                {
                    error.WriteLine("Your sign-in cannot change restaurants. Ask an owner to add you to oggio_restaurant_writer.");
                    return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
                }
                var all = Read(target);
                var found = all.FirstOrDefault(x => x.Slug == slug) ?? FromOldLink(target, all, slug);
                if (found == null)
                {
                    error.WriteLine("No restaurant has that link. Copy it from Oggio Admin › Restaurants.");
                    return report.Finish("invalid", ExitCodes.Usage, new { }, "Nothing was changed.");
                }
                var status = Statuses.GetValueOrDefault(verb);
                if (status == "published" && Missing(found) is { Length: > 0 } missing)
                {
                    error.WriteLine("It cannot be published yet. It is missing: " + string.Join(", ", missing) + ".");
                    return report.Finish("invalid", ExitCodes.Usage, new { restaurant = found.Slug, missing }, "Nothing was changed.");
                }
                if (status != null && found.Status == status)
                    return report.Finish("unchanged", ExitCodes.Success, new { restaurant = found.Slug, status }, $"{found.Name} is already {status}.");
                var words = verb == "remove" ? $"remove {found.Name} and its {Count(found.Photos, "photo", "photos")}" : $"make {found.Name} {status}";
                if (preview) return report.Finish("dry-run", ExitCodes.Success, new { restaurant = found.Slug, would = verb }, "Would " + words + ".");
                if (!Apply(target, verb, found, status, environment.Clock.GetUtcNow().UtcTicks))
                {
                    error.WriteLine(verb == "remove" || status != "published"
                        ? "The restaurant changed or went away while og ran. Run the command again."
                        : "The database refused to publish it: it is missing details. Check it in Oggio Admin.");
                    return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was changed.");
                }
                return report.Finish("completed", ExitCodes.Success, new { restaurant = found.Slug, changed = verb },
                    (verb == "remove" ? "Removed " : "Made ") + found.Name + (verb == "remove" ? "." : " " + status + "."));
            }
            catch (OperationCanceledException) { error.WriteLine("Cancelled."); }
            catch (DbException) { error.WriteLine("og could not change the restaurant. Nothing was changed that og can name; check it with og restaurants show."); }
            catch (Exception) { error.WriteLine("og could not complete the command."); }
            return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was changed.");
        }
    }

    // The same details the admin API asks for before a restaurant goes public (L2-374 criterion 4, L2-377 criterion 2).
    private static string[] Missing(Stored x)
    {
        var missing = new List<string>();
        if (x.Cuisine.Trim().Length == 0) missing.Add("cuisine");
        if (x.Summary.Trim().Length == 0) missing.Add("summary");
        if (x.Address.Trim().Length == 0) missing.Add("address");
        if (x.Area.Trim().Length == 0) missing.Add("area");
        if ((JsonNode.Parse(x.Hours)?.AsArray().Count ?? 0) == 0) missing.Add("hours");
        if (x.NoAlt > 0) missing.Add("photo alt text");
        return [.. missing];
    }

    private static bool Apply(Target target, string verb, Stored found, string? status, long ticks)
    {
        using var transaction = target.Connection.BeginTransaction();
        using var command = target.Connection.CreateCommand();
        command.Transaction = transaction;
        if (target.Production)
        {
            command.CommandType = System.Data.CommandType.StoredProcedure;
            command.CommandText = verb == "remove" ? "dbo.RemoveRestaurant" : "dbo.SetRestaurantStatus";
            Add(command, "@Id", found.Id);
            if (verb != "remove")
            {
                Add(command, "@Status", status!);
                Add(command, "@UpdatedTicks", ticks);
                Add(command, "@UpdatedBy", Actor);
            }
            var changed = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
            if (changed) transaction.Commit();
            return changed;
        }
        // SQLite does not follow the cascades, so the children go first.
        var id = found.Id.ToString().ToUpperInvariant();
        if (verb == "remove")
        {
            command.CommandText = "DELETE FROM RestaurantPhotos WHERE RestaurantId = @Id; DELETE FROM RestaurantSlugs WHERE RestaurantId = @Id; DELETE FROM Restaurants WHERE Id = @Id";
            Add(command, "@Id", id);
        }
        else
        {
            command.CommandText = "UPDATE Restaurants SET Status = @Status, UpdatedTicks = @UpdatedTicks, UpdatedBy = @UpdatedBy WHERE Id = @Id";
            Add(command, "@Id", id);
            Add(command, "@Status", status!);
            Add(command, "@UpdatedTicks", ticks);
            Add(command, "@UpdatedBy", Actor);
        }
        var rows = command.ExecuteNonQuery();
        transaction.Commit();
        return rows > 0;
    }

    private static void Add(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    /// <summary>L2-383 criterion 8: the restaurant each key names, by its link (an old link too) or its ID, as an ID the collection holds. Null when it names none.</summary>
    internal static (string Key, string? Id, string? Slug)[] Resolve(Target target, string[] keys)
    {
        var all = Read(target);
        return [.. keys.Select(key =>
        {
            var found = all.FirstOrDefault(x => Same(x.Slug, key) || (Guid.TryParseExact(key, "N", out var id) && Key(x.Id) == id.ToString()))
                ?? FromOldLink(target, all, key);
            return (key, found is null ? null : Guid.Parse(Key(found.Id)).ToString("N"), found?.Slug);
        })];
    }

    private static Stored[] Read(Target target)
    {
        var prefix = target.Production ? "dbo." : "";
        using var photos = target.Connection.CreateCommand();
        photos.CommandText = $"SELECT RestaurantId, IsCover, Alt, Id, Origin FROM {prefix}RestaurantPhotos ORDER BY Position";
        var pictures = new Dictionary<string, List<Picture>>();
        var count = new Dictionary<string, (int Photos, bool Cover)>();
        var noAlt = new Dictionary<string, int>();
        using (var reader = photos.ExecuteReader())
            while (reader.Read())
            {
                var key = Key(reader.GetValue(0));
                var (n, cover) = count.GetValueOrDefault(key);
                count[key] = (n + 1, cover || Convert.ToBoolean(reader.GetValue(1), CultureInfo.InvariantCulture));
                pictures.TryAdd(key, []);
                pictures[key].Add(new(Key(reader.GetValue(3)).Replace("-", ""), reader.GetString(2), Convert.ToBoolean(reader.GetValue(1), CultureInfo.InvariantCulture), reader.GetString(4)));
                if (string.IsNullOrWhiteSpace(reader.GetString(2))) noAlt[key] = noAlt.GetValueOrDefault(key) + 1;
            }
        using var command = target.Connection.CreateCommand();
        command.CommandText = "SELECT Id, Slug, Name, Cuisine, Area, PriceRange, Status, Summary, Address, Website, Phone, BookingLink, Hours, UpdatedBy, Description, Latitude, Longitude, TimeZone, FamilyDetails, DietaryOptions, UpdatedTicks " +
            $"FROM {prefix}Restaurants";
        var rows = new List<Stored>();
        using var restaurants = command.ExecuteReader();
        while (restaurants.Read())
        {
            var id = restaurants.GetValue(0);
            var (n, cover) = count.GetValueOrDefault(Key(id));
            rows.Add(new(id is Guid guid ? guid : Guid.Parse(id.ToString()!), restaurants.GetString(1), restaurants.GetString(2), restaurants.GetString(3),
                restaurants.GetString(4), restaurants.IsDBNull(5) ? null : Convert.ToInt32(restaurants.GetValue(5), CultureInfo.InvariantCulture),
                restaurants.GetString(6), restaurants.GetString(7), restaurants.GetString(8), restaurants.GetString(9), restaurants.GetString(10),
                restaurants.GetString(11), restaurants.GetString(12), restaurants.GetString(13), n, cover, noAlt.GetValueOrDefault(Key(id)))
            {
                Description = restaurants.GetString(14), Latitude = restaurants.IsDBNull(15) ? null : restaurants.GetDouble(15),
                Longitude = restaurants.IsDBNull(16) ? null : restaurants.GetDouble(16), TimeZone = restaurants.GetString(17),
                FamilyDetails = restaurants.GetString(18), DietaryOptions = restaurants.GetString(19),
                UpdatedTicks = Convert.ToInt64(restaurants.GetValue(20), CultureInfo.InvariantCulture),
                Pictures = pictures.TryGetValue(Key(id), out var own) ? [.. own] : []
            });
        }
        return [.. rows];
    }

    // SQLite keeps an ID as text in capitals, SQL Server as a Guid in lower case.
    private static string Key(object id) => (id is Guid guid ? guid.ToString() : id.ToString()!).ToLowerInvariant();

    // L2-376 criterion 2: an old link opens the restaurant that had it.
    private static Stored? FromOldLink(Target target, Stored[] all, string slug)
    {
        using var command = target.Connection.CreateCommand();
        command.CommandText = $"SELECT RestaurantId FROM {(target.Production ? "dbo." : "")}RestaurantSlugs WHERE Slug = @slug";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@slug";
        parameter.Value = slug;
        command.Parameters.Add(parameter);
        var id = command.ExecuteScalar();
        return id is null ? null : all.FirstOrDefault(x => Key(x.Id) == Key(id));
    }

    private static bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string Price(int? range) => range is >= 1 and <= 4 ? new string('$', range.Value) : "no price";

    private static string Count(int number, string one, string many) =>
        number.ToString(CultureInfo.InvariantCulture) + " " + (number == 1 ? one : many);

    private static JsonObject Summary(Stored x) => new()
    {
        ["restaurant"] = x.Slug, ["name"] = x.Name, ["status"] = x.Status, ["cuisine"] = x.Cuisine, ["area"] = x.Area,
        ["priceRange"] = x.PriceRange, ["photos"] = x.Photos, ["hasCover"] = x.Cover
    };

    private static JsonObject Detail(Stored x)
    {
        var detail = Summary(x);
        detail["id"] = x.Id;
        detail["summary"] = x.Summary;
        detail["address"] = x.Address;
        detail["website"] = x.Website;
        detail["phone"] = x.Phone;
        detail["bookingLink"] = x.BookingLink;
        detail["hours"] = JsonNode.Parse(x.Hours);
        detail["updatedBy"] = x.UpdatedBy;
        detail["pictures"] = new JsonArray([.. x.Pictures.Select(p => (JsonNode?)new JsonObject { ["image"] = p.Id, ["alt"] = p.Alt, ["cover"] = p.Cover, ["generated"] = p.Origin == "generated" })]);
        return detail;
    }

    private static void Show(Stored x, TextWriter output)
    {
        output.WriteLine($"{x.Name} (oggio.ca/restaurants/{x.Slug})");
        output.WriteLine($"Status: {x.Status}");
        output.WriteLine($"Cuisine: {x.Cuisine}   Area: {x.Area}   Price: {Price(x.PriceRange)}");
        output.WriteLine($"Summary: {x.Summary}");
        output.WriteLine($"Address: {x.Address}");
        output.WriteLine($"Website: {x.Website}   Phone: {x.Phone}   Booking: {x.BookingLink}");
        output.WriteLine(x.Photos == 0 ? "Photos: none" : $"Photos: {x.Photos}, {(x.Cover ? "with a cover" : "no cover")}");
        foreach (var picture in x.Pictures)
            output.WriteLine($"  {picture.Id}  {(picture.Cover ? "cover  " : "")}{(picture.Origin == "generated" ? "generated  " : "")}{(picture.Alt.Length == 0 ? "no alt text" : picture.Alt)}");
        output.WriteLine("Hours:");
        var periods = JsonNode.Parse(x.Hours)?.AsArray() ?? [];
        string[] days = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
        foreach (var period in periods.OrderBy(p => (int)p!["weekday"]!).ThenBy(p => (string)p!["opens"]!))
            output.WriteLine($"  {days[(int)period!["weekday"]!]}  {(string)period["opens"]!} to {(string)period["closes"]!}");
        if (periods.Count == 0) output.WriteLine("  none");
        output.WriteLine($"Last changed by {x.UpdatedBy}");
    }
}
