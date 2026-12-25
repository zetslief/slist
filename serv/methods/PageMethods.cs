using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

using HtmlT;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using Serv.Db;

namespace Serv.Methods;

public static class PageMethods
{
    public static async Task<Results<ContentHttpResult, InternalServerError<string>>> GetRootPage(
        SlistDb db, ComponentProvider componentProvider)
    {
        var sharedComponenets = componentProvider.GetSharedComponent();
        if (!componentProvider.GetComponent("./pages/index").Try(out var index, out var error)
            || !componentProvider.GetComponent("./pages/slist").Try(out var slist, out error)
            || !componentProvider.GetComponent("./pages/slistitem").Try(out var slistItem, out error))
        {
            return TypedResults.InternalServerError($"Failed to find all componenets: {error}");
        }
        Dictionary<List, List<Item>> data = await db.Lists.ToDictionaryAsync(l => l, l => new List<Item>());
        var itemsData = await db.Items.Include(i => i.List).ToArrayAsync();
        foreach (var item in itemsData) data[item.List].Add(item);
        var slists = data
            .Select(pair => CreateListComponent(slist, index, pair.Key, pair.Value).Build())
            .ToImmutableArray();
        var component = ComponentBuilder.FromHtml(index.Html)
            .AddChild("sliststyles", ComponentBuilder.FromCss(sharedComponenets.Css, index.Css, slist.Css, slistItem.Css).Build())
            .AddChild("slistscript", ComponentBuilder.FromJs(sharedComponenets.Js, index.Js, slist.Js, slistItem.Js).Build())
            .AddChild("slistlists", ComponentBuilder.List(slists))
            .AddChild("slistitemtemplate", ComponentBuilder.FromHtml(slistItem.Html)
                .AddChild("slistitemlabel", ComponentBuilder.Text("ITEM_TEMPLATE"))
                .Build())
            .Build();
        return TypedResults.Content(new HtmlTemplate().Render(component), "text/html");
    }

    public static Results<ContentHttpResult, InternalServerError<string>> GetLoginPage(
        ComponentProvider componentProvider)
    {
        var folder = "./pages/login";
        var loginComponents = componentProvider.GetComponent(folder);
        if (!loginComponents.Try(out var login, out var error))
            return TypedResults.InternalServerError($"Failed to find all componenets: {error}");
        var component = ComponentBuilder.FromHtml(login.Html)
            .AddChild("sliststyles", ComponentBuilder.FromCss(login.Css).Build())
            .AddChild("slistscript", ComponentBuilder.FromJs(login.Js).Build())
            .Build();
        return TypedResults.Content(new HtmlTemplate().Render(component), "text/html");
    }

    public static async Task<Results<ContentHttpResult, BadRequest<string>, InternalServerError<string>>> GetListPageAsync(
        Guid listId, SlistDb db, ComponentProvider componentProvider)
    {
        var list = await db.Lists.FirstOrDefaultAsync(l => l.Id == listId);
        if (list is null) return TypedResults.BadRequest($"List '{listId} not found.");
        var items = await db.Items.Include(i => i.List).Where(i => i.List.Id == listId).ToArrayAsync();
        var shared = componentProvider.GetSharedComponent();
        if (!componentProvider.GetComponent("./pages/list").Try(out var listComponents, out var error)
            || !componentProvider.GetComponent("./pages/slist").Try(out var slistComponents, out error)
            || !componentProvider.GetComponent("./pages/slistitem").Try(out var slistItemComponents, out error))
        {
            return TypedResults.InternalServerError($"Failed to find all componenets: {error}");
        }
        var slist = CreateListComponent(slistComponents, slistItemComponents, list, items);
        var component = ComponentBuilder.FromHtml(listComponents.Html)
            .AddChild("sliststyles", ComponentBuilder.FromCss(shared.Css, listComponents.Css, slistComponents.Css, slistItemComponents.Css).Build())
            .AddChild("slistscript", ComponentBuilder.FromJs(shared.Js, listComponents.Js, slistComponents.Js, slistItemComponents.Js).Build())
            .AddChild("slist", slist.Build())
            .AddChild("slistitemtemplate", ComponentBuilder.FromHtml(slistItemComponents.Html)
                .AddChild("slistitemlabel", ComponentBuilder.Text("ITEM_TEMPLATE"))
                .Build())
            .Build();
        return TypedResults.Content(new HtmlTemplate().Render(component), "text/html");
    }

    private static HtmlComponentBuilder CreateListComponent(
        PageComponents slistComponents,
        PageComponents slistItemComponents,
        List list,
        IReadOnlyCollection<Item> items) => ComponentBuilder.FromHtml(slistComponents.Html)
            .AddChild("slisttitle", ComponentBuilder.Text(list.Title))
            .AddData("slist-id", list.Id.ToString())
            .AddData("progress-value", items.Count(i => i.Checked).ToString())
            .AddData("progress-max", items.Count.ToString())
            .AddChild("slistitems", ComponentBuilder.List(items.Select(item => ComponentBuilder.FromHtml(slistItemComponents.Html)
                .AddChild("slistitemlabel", ComponentBuilder.Text(item.Name))
                .AddData("slist-item-id", item.Id.ToString())
                .AddData("checkedvalue", item.Checked ? "checked" : string.Empty)
                .Build())));
}

public readonly union Result<TValue, TError>(TValue, TError)
{
    public Result<TValue, TError> AndThen(Func<TValue, Result<TValue, TError>> func) => this switch
    {
        TValue value => func(value),
        TError error => error,
        null => throw new InvalidOperationException($"{GetType()} has no value."),
    };

    public Result<TNewValue, TError> Map<TNewValue>(Func<TValue, Result<TNewValue, TError>> func) => this switch
    {
        TValue value => func(value),
        TError error => error,
        null => throw new InvalidOperationException($"{GetType()} has no value."),
    };

    public bool Try([NotNullWhen(true)] out TValue? value, [NotNullWhen(false)] out TError? error)
    {
        switch (this)
        {
            case TValue v:
                value = v;
                error = default; // Why null cannot be used here?
                return true;
            case TError e:
                value = default; // Why null cannot be used here?
                error = e;
                return false;
            default:
                throw new InvalidOperationException($"{GetType()} has no value or error.");
        }
    }
}

public record PageComponents(string Html, string Css, string Js);
public record SharedComponents(string Css, string Js);
public record FileNotFound(string Path);

public class ComponentProvider
{
    public Result<PageComponents, FileNotFound> GetComponent(string folder)
    {
        static Result<string, FileNotFound> Read(string folder, string file)
        {
            var path = Path.Join(folder, file);
            return File.Exists(path) ? File.ReadAllText(path) : new FileNotFound(path);
        }

        return Read(folder,  "index.html")
            .Map(html => Read(folder, "styles.css").Map<(string html, string css)>(css => (html, css)))
            .Map(pair => Read(folder, "script.js").Map<PageComponents>(js => new PageComponents(pair.html, pair.css, js)));
    }

    public SharedComponents GetSharedComponent()
        => new(File.ReadAllText("./pages/shared/styles.css"), File.ReadAllText("./pages/shared/script.js"));

    public string? FindFile(string folder, string name)
    {
        var file = Path.Join(folder, name);
        return File.Exists(file) ? file : null;
    }
}