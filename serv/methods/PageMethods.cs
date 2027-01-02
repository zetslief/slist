using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using DoctypeHtml.Parser;

using HtmlT;

using Serv.Db;

namespace Serv.Methods;

public static class PageMethods
{
    private static readonly ActivitySource Trace = new(typeof(PageMethods).FullName ?? nameof(PageMethods));

    public static async Task<Results<ContentHttpResult, InternalServerError<string>>> GetRootPage(
        SlistDb db, ComponentProvider componentProvider)
    {
        static async Task<Dictionary<List, List<Item>>> FetchDataAsync(SlistDb db)
        {
            using var rendering = Trace.StartActivity("Database Access");
            Dictionary<List, List<Item>> data = await db.Lists.ToDictionaryAsync(l => l, l => new List<Item>());
            var itemsData = await db.Items.Include(i => i.List).ToArrayAsync();
            foreach (var item in itemsData) data[item.List].Add(item);
            return data;
        }

        static Results<ContentHttpResult, InternalServerError<string>> Render(ComponentProvider componentProvider, Dictionary<List, List<Item>> data)
        {
            using var rendering = Trace.StartActivity("Rendering");
            if (componentProvider.GetSharedComponent().TryError(out var sharedComponents, out var error)
            || componentProvider.GetComponent("./pages/index").TryError(out var index, out error)
            || componentProvider.GetComponent("./pages/slist").TryError(out var slist, out error)
            || componentProvider.GetComponent("./pages/slistitem").TryError(out var slistItem, out error))
            {
                return TypedResults.InternalServerError($"Failed to find all componenets: {error}");
            }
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
            };
        }

        return Render(componentProvider, await FetchDataAsync(db));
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
        };
    }

    public static async Task<Results<ContentHttpResult, BadRequest<string>, InternalServerError<string>>> GetListPageAsync(
        Guid listId, SlistDb db, ComponentProvider componentProvider)
    {
        static async Task<(List, Item[])?> FetchDataAsync(SlistDb db, Guid listId)
        {
            var list = await db.Lists.FirstOrDefaultAsync(l => l.Id == listId);
            return list is null ? null : (list, await db.Items.Include(i => i.List).Where(i => i.List.Id == listId).ToArrayAsync());
        }

        static Results<ContentHttpResult, BadRequest<string>, InternalServerError<string>> Render(ComponentProvider componentProvider, List list, Item[] items)
        {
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
            };
        }

        return await FetchDataAsync(db, listId) switch
        {
            null => TypedResults.BadRequest($"List '{listId} not found."),
            var (list, items) => Render(componentProvider, list, items)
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
