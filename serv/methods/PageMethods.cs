using System.Collections.Immutable;
using DoctypeHtml.Parser;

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
        if (componentProvider.GetSharedComponent().TryError(out var sharedComponents, out var error)
            || componentProvider.GetComponent("./pages/index").TryError(out var index, out error)
            || componentProvider.GetComponent("./pages/slist").TryError(out var slist, out error)
            || componentProvider.GetComponent("./pages/slistitem").TryError(out var slistItem, out error))
        {
            return TypedResults.InternalServerError($"Failed to find all componenets: {error}");
        }
        Dictionary<List, List<Item>> data = await db.Lists.ToDictionaryAsync(l => l, l => new List<Item>());
        var itemsData = await db.Items.Include(i => i.List).ToArrayAsync();
        foreach (var item in itemsData) data[item.List].Add(item);
        var slists = data
            .Select(pair => CreateListComponent(slist, slistItem, pair.Key, pair.Value))
            .ToImmutableArray();
        var component = ComponentBuilder.FromHtml(index.Html)
            .AddChild("sliststyles", ComponentBuilder.FromCss(sharedComponents.Css, index.Css, slist.Css, slistItem.Css).Build())
            .AddChild("slistscript", ComponentBuilder.FromJs(sharedComponents.Js, index.Js, slist.Js, slistItem.Js).Build())
            .AddChild("slistlists", ComponentBuilder.List(slists))
            .AddChild("slistitemtemplate", ComponentBuilder.FromHtml(slistItem.Html)
                .AddChild("slistitemlabel", ComponentBuilder.Text("ITEM_TEMPLATE"))
                .Build())
            .Build();
        return new HtmlTemplate().Render(component) switch
        {
            string str => TypedResults.Content(str, "text/html"),
            TokenizerError tokenizerError => TypedResults.InternalServerError(tokenizerError.ToString()),
            EmptyUnionError empty => TypedResults.InternalServerError(empty.ToString()),
        };
    }

    public static Results<ContentHttpResult, InternalServerError<string>> GetLoginPage(
        ComponentProvider componentProvider)
    {
        var loginComponents = componentProvider.GetComponent("./pages/login");
        if (loginComponents.TryError(out var login, out var error))
            return TypedResults.InternalServerError($"Failed to find all componenets: {error}");
        var component = ComponentBuilder.FromHtml(login.Html)
            .AddChild("sliststyles", ComponentBuilder.FromCss(login.Css).Build())
            .AddChild("slistscript", ComponentBuilder.FromJs(login.Js).Build())
            .Build();
        return new HtmlTemplate().Render(component) switch
        {
            string str => TypedResults.Content(str, "text/html"),
            TokenizerError tokenizerError => TypedResults.InternalServerError(tokenizerError.ToString()),
            EmptyUnionError empty => TypedResults.InternalServerError(empty.ToString()),
        };
    }

    public static async Task<Results<ContentHttpResult, BadRequest<string>, InternalServerError<string>>> GetListPageAsync(
        Guid listId, SlistDb db, ComponentProvider componentProvider)
    {
        var list = await db.Lists.FirstOrDefaultAsync(l => l.Id == listId);
        if (list is null) return TypedResults.BadRequest($"List '{listId} not found.");
        var items = await db.Items.Include(i => i.List).Where(i => i.List.Id == listId).ToArrayAsync();
        if (componentProvider.GetSharedComponent().TryError(out var shared, out var error)
            || componentProvider.GetComponent("./pages/list").TryError(out var listComponents, out error)
            || componentProvider.GetComponent("./pages/slist").TryError(out var slistComponents, out error)
            || componentProvider.GetComponent("./pages/slistitem").TryError(out var slistItemComponents, out error))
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
        return new HtmlTemplate().Render(component) switch
        {
            string str => TypedResults.Content(str, "text/html"),
            TokenizerError tokenizerError => TypedResults.InternalServerError(tokenizerError.ToString()),
            EmptyUnionError empty => TypedResults.InternalServerError(empty.ToString()),
        };
    }

    private static HtmlComponentBuilder CreateListComponent(
        PageComponents slistComponents, PageComponents slistItemComponents, List list, IReadOnlyCollection<Item> items)
        => ComponentBuilder.FromHtml(slistComponents.Html)
            .AddChild("slisttitle", ComponentBuilder.Text(list.Title))
            .AddData("slist-id", list.Id.ToString())
            .AddData("progress-value", items.Count(i => i.Checked).ToString())
            .AddData("progress-max", items.Count.ToString())
            .AddChild("slistitems", ComponentBuilder.List(items.Select(item => ComponentBuilder.FromHtml(slistItemComponents.Html)
                .AddChild("slistitemlabel", ComponentBuilder.Text(item.Name))
                .AddData("slist-item-id", item.Id.ToString())
                .AddData("checkedvalue", item.Checked ? "checked" : string.Empty))));
}

public record PageComponents(string Html, string Css, string Js);
public record SharedComponents(string Css, string Js);
public record FileNotFound(string Path);

public class ComponentProvider
{
    public Result<PageComponents, FileNotFound> GetComponent(string folder)
        => Read(folder, "index.html").Try(out var html, out var error)
            && Read(folder, "styles.css").Try(out var css, out error)
            && Read(folder, "script.js").Try(out var js, out error)
            ? new PageComponents(html, css, js) : error;

    public Result<SharedComponents, FileNotFound> GetSharedComponent()
        => Read("./pages/shared/", "styles.css").Try(out var styles, out var error)
            && Read("./pages/shared", "script.js").Try(out var script, out error)
            ? new SharedComponents(styles, script) : error;


    public string? FindFile(string folder, string name) => File.Exists(Path.Join(folder, name))
        ? Path.Join(folder, name) : null;

    private static Result<string, FileNotFound> Read(string folder, string file) => File.Exists(Path.Join(folder, file))
        ? File.ReadAllText(Path.Join(folder, file))
        : new FileNotFound(Path.Join(folder, file));
}