using Serv.Db;
using Serv.Mapper;

using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Serv.Methods;

public static class ItemDataMethods
{
    public async static Task<Results<JsonHttpResult<Dto.Item>, NotFound<string>>> GetItemAsync(
        Guid itemId, SlistDb db)
    {
        var maybeItem = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId);
        return maybeItem is null
            ? TypedResults.NotFound($"Item: '{itemId}' is not found.")
            : TypedResults.Json(maybeItem.ToDto());
    }

    public async static Task<Results<JsonHttpResult<Dto.Item>, BadRequest<string>>> AppendItemAsync(
        Dto.NewItem newItem, SlistDb db)
    {
        var maybeList = await db.Lists.FirstOrDefaultAsync(l => l.Id == newItem.ListId);
        if (maybeList is null) return TypedResults.BadRequest($"List {newItem.ListId} not found");
        var newItemEntity = db.Items.Add(newItem.ToEntity(maybeList));
        await db.SaveChangesAsync();
        return TypedResults.Json(newItemEntity.Entity.ToDto());
    }

    public async static Task<Results<JsonHttpResult<Dto.Item>, BadRequest<string>>> ToggleItemAsync(
        Guid itemId, SlistDb db)
    {
        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId);
        if (item is null) return TypedResults.BadRequest($"Failed to find item '{itemId}'");
        item.Checked = !item.Checked;
        item.LastModified = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return TypedResults.Json(item.ToDto());
    }

    public async static Task<Results<Ok, BadRequest<string>>> UpdateItemAsync(
        Guid itemId, Dto.ItemUpdate update, SlistDb db)
    {
        var maybeItem = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId);   
        if (maybeItem is null) return TypedResults.BadRequest($"Item not found: '{itemId}'");
        maybeItem.Name = update.Name;
        maybeItem.LastModified = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return TypedResults.Ok();
    }

    public async static Task<Results<JsonHttpResult<Dto.DeletedItem>, NotFound, InternalServerError<string>>> DeleteItemAsync(
        Guid itemId, SlistDb db)
    {
        var deleted = await db.Items.Where(i => i.Id == itemId).ExecuteDeleteAsync();
        return deleted switch
        {
            0 => TypedResults.NotFound(),
            1 => TypedResults.Json<Dto.DeletedItem>(new(itemId)),
            _ => TypedResults.InternalServerError($"Deleted {deleted} item while trying to delete `{itemId}`"),
        };
    }
}
